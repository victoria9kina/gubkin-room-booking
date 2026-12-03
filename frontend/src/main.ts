import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { Component, ElementRef, computed, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { bootstrapApplication } from '@angular/platform-browser';
import { Observable, forkJoin } from 'rxjs';
import { Booking, BookingApi, Room, statuses, types } from './api';

const campusClock = new Intl.DateTimeFormat('sv-SE', {
  timeZone: 'Europe/Moscow', dateStyle: 'short', timeStyle: 'short'
});
const weekDays = ['Понедельник', 'Вторник', 'Среда', 'Четверг', 'Пятница', 'Суббота', 'Воскресенье'];

function moveDate(date: string, days: number) {
  const utc = new Date(date + 'T12:00:00Z');
  utc.setUTCDate(utc.getUTCDate() + days);
  return utc.toISOString().slice(0, 10);
}

function monday(date: string) {
  const day = new Date(date + 'T12:00:00Z').getUTCDay();
  return moveDate(date, -((day + 6) % 7));
}

const pairStarts = ['08:30', '10:15', '12:00', '14:00', '15:45', '17:30', '19:15'];

function pairEnd(start: string) {
  const [hours, minutes] = start.split(':').map(Number);
  const end = hours * 60 + minutes + 90;
  return String(Math.floor(end / 60)).padStart(2, '0') + ':' + String(end % 60).padStart(2, '0');
}

@Component({
  selector: 'booking-app',
  imports: [FormsModule],
  templateUrl: './app.html'
})
class BookingApp {
  readonly api = inject(BookingApi);
  readonly types = types;
  readonly statuses = statuses;
  readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  readonly page = signal<'calendar' | 'bookings'>('calendar');
  readonly today = campusClock.format(new Date()).slice(0, 10);
  readonly currentWeek = monday(this.today);
  readonly week = signal(this.currentWeek);
  readonly days = computed(() => weekDays.map((name, index) => {
    const date = moveDate(this.week(), index);
    return { name, date, label: date.slice(8, 10) + '.' + date.slice(5, 7), closed: index === 6 };
  }));
  readonly slots = pairStarts.map((start, index) => ({
    start, end: pairEnd(start), displayUntil: pairStarts[index + 1] ?? '21:00'
  }));
  readonly rooms = signal<Room[]>([]);
  readonly bookings = signal<Booking[]>([]);
  readonly visibleBookings = computed(() => this.bookings().filter(booking => booking.status !== 'Cancelled'));
  readonly calendar = computed(() => {
    const rows = new Map<string, Booking[]>();
    const days = new Set(this.days().map(day => day.date));
    for (const booking of this.bookings()) {
      if (!days.has(booking.date) || !this.isActive(booking)) continue;
      for (const slot of this.slots) {
        if (booking.start.slice(0, 5) >= slot.displayUntil || slot.start >= booking.end.slice(0, 5)) continue;
        const key = booking.date + '-' + slot.start;
        const items = rows.get(key) ?? [];
        items.push(booking);
        rows.set(key, items);
      }
    }
    return rows;
  });
  readonly roomNames = computed(() => new Map(this.rooms().map(room => [room.id, room.number])));
  readonly available = signal<Room[]>([]);
  readonly filter = signal('');
  readonly building = signal('');
  readonly floor = signal<number | null>(null);
  readonly buildings = computed(() => [...new Set(this.available().map(room => room.building))].sort());
  readonly floors = computed(() => [...new Set(this.available()
    .filter(room => !this.building() || room.building === this.building())
    .map(room => room.floor))].sort((a, b) => a - b));
  readonly filteredRooms = computed(() => {
    const query = this.filter().trim().toLowerCase();
    return this.available().filter(room =>
      (!this.building() || room.building === this.building()) &&
      (this.floor() === null || room.floor === this.floor()) &&
      (room.number + ' ' + room.building + ' ' + types[room.type]).toLowerCase().includes(query))
      .sort((a, b) => a.building.localeCompare(b.building) || a.floor - b.floor ||
        a.number.localeCompare(b.number, 'ru', { numeric: true }));
  });
  readonly busy = signal(false);
  readonly error = signal('');
  readonly slotError = signal('');
  readonly notice = signal('');
  login = '';
  password = '';
  date = '';
  start = '';
  end = '';
  roomId: number | null = null;
  purpose = '';
  editingId: number | null = null;
  deleting = signal<Booking | null>(null);
  selectedRoom() { return this.available().find(room => room.id === this.roomId); }

  signIn() {
    this.run(this.api.login(this.login.trim(), this.password), () => {
      this.password = '';
      this.run(forkJoin({ rooms: this.api.rooms(), bookings: this.api.bookings() }), result => {
        this.rooms.set(result.rooms);
        this.bookings.set(result.bookings);
      });
    }, this.error, true);
  }

  signOut() {
    this.api.session.set(null);
    this.rooms.set([]);
    this.bookings.set([]);
    this.notice.set('');
    this.error.set('');
    this.page.set('calendar');
    this.week.set(this.currentWeek);
    this.deleting.set(null);
  }

  nextWeek() { this.week.update(date => moveDate(date, 7)); }

  isActive(booking: Booking) {
    return booking.status === 'Approved' || booking.status === 'Pending';
  }

  canBook(date: string, start: string, end: string) {
    if (date <= moveDate(this.today, 14) && date + ' ' + start >= campusClock.format(new Date())) {
      return !this.bookings().some(booking => booking.date === date && this.isActive(booking) &&
        booking.start.slice(0, 5) < end && start < booking.end.slice(0, 5));
    }
    return false;
  }

  openSlot(date: string, start: string, end: string, booking?: Booking) {
    this.editingId = booking?.id ?? null;
    this.date = date;
    this.start = start;
    this.end = end;
    this.purpose = booking?.purpose ?? '';
    this.filter.set('');
    this.setBuilding('');
    this.dialog().nativeElement.showModal();
    this.loadAvailable(booking?.roomId ?? null);
  }

  editBooking(booking: Booking) {
    this.openSlot(booking.date, booking.start.slice(0, 5), booking.end.slice(0, 5), booking);
  }

  floorLabel(floor: number, building: string) {
    return floor === -1 && building === 'Корпус 1' ? 'ЦА цокольный (−1)' : floor + ' этаж';
  }

  setBuilding(building: string) {
    this.building.set(building);
    this.setFloor(null);
  }

  setFloor(floor: number | null) {
    this.floor.set(floor);
    this.roomId = null;
  }

  loadAvailable(preferredRoom = this.roomId) {
    this.available.set([]);
    this.roomId = null;
    this.slotError.set('');
    if (!this.date || !this.end || !this.start) {
      this.slotError.set('Укажи дату, начало и окончание.');
      return;
    }
    this.run(this.api.available(this.date, this.start, this.end, this.editingId), rooms => {
      this.available.set(rooms);
      if (this.building() && !this.buildings().includes(this.building())) this.setBuilding('');
      const floor = this.floor();
      if (floor !== null && !this.floors().includes(floor)) this.setFloor(null);
      if (rooms.some(room => room.id === preferredRoom)) this.roomId = preferredRoom;
    }, this.slotError);
  }

  saveBooking() {
    const room = this.selectedRoom();
    if (!room || !this.purpose.trim()) return;
    const editingId = this.editingId;
    this.run(this.api.save({
      roomId: room.id, date: this.date, start: this.start, end: this.end,
      purpose: this.purpose.trim()
    }, editingId), booking => {
      this.bookings.update(rows => editingId === null
        ? [...rows, booking]
        : rows.map(row => row.id === booking.id ? booking : row));
      this.notice.set(editingId === null ? 'Аудитория ' + room.number + ' забронирована.' : 'Изменения сохранены.');
      this.dialog().nativeElement.close();
    }, this.slotError);
  }

  deleteBooking(id: number) {
    this.run(this.api.delete(id), () => {
      this.bookings.update(rows => rows.filter(row => row.id !== id));
      this.deleting.set(null);
      this.notice.set('Бронь удалена.');
    });
  }

  private run<T>(request: Observable<T>, success: (value: T) => void, target = this.error, signingIn = false) {
    if (this.busy()) return;
    target.set('');
    this.busy.set(true);
    request.subscribe({
      next: value => {
        this.busy.set(false);
        success(value);
      },
      error: (error: HttpErrorResponse) => {
        this.busy.set(false);
        const message = error.error?.detail || error.error?.title || 'Запрос не выполнен. Попробуй ещё раз.';
        if (error.status === 401 && !signingIn) {
          this.dialog().nativeElement.close();
          this.signOut();
          this.error.set(message);
        } else {
          target.set(message);
        }
      }
    });
  }
}

bootstrapApplication(BookingApp, { providers: [provideHttpClient()] }).catch(console.error);
