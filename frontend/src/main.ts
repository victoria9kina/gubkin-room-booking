import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { bootstrapApplication } from '@angular/platform-browser';
import { Observable } from 'rxjs';
import { Booking, BookingApi, Room, roles, statuses, types } from './api';

@Component({
  selector: 'booking-app',
  imports: [FormsModule],
  templateUrl: './app.html'
})
class BookingApp {
  readonly api = inject(BookingApi);
  readonly roles = roles;
  readonly types = types;
  readonly statuses = statuses;
  readonly roomTypes = Object.keys(types) as (keyof typeof types)[];
  readonly page = signal<'rooms' | 'room' | 'bookings'>('rooms');
  readonly rooms = signal<Room[]>([]);
  readonly roomNames = signal<Record<number, string>>({});
  readonly selected = signal<Room | null>(null);
  readonly schedule = signal<Booking[]>([]);
  readonly bookings = signal<Booking[]>([]);
  readonly error = signal('');
  readonly notice = signal('');
  readonly busy = signal(false);
  readonly today = new Intl.DateTimeFormat('sv-SE', { timeZone: 'Europe/Moscow' }).format(new Date());
  login = '';
  password = '';
  capacity: number | null = null;
  type = '';
  projector = '';
  date = this.today;
  start = '';
  end = '';
  purpose = '';
  attendees: number | null = 1;

  signIn() {
    if (!this.login.trim() || !this.password) return;
    this.run(this.api.login(this.login.trim(), this.password), () => {
      this.password = '';
      this.roomsPage();
    }, true);
  }

  signOut() {
    this.api.session.set(null);
    this.password = '';
    this.rooms.set([]);
    this.roomNames.set({});
    this.selected.set(null);
    this.bookings.set([]);
    this.schedule.set([]);
    this.capacity = null;
    this.type = '';
    this.projector = '';
    this.error.set('');
    this.notice.set('');
    this.page.set('rooms');
  }

  roomsPage() {
    this.page.set('rooms');
    this.notice.set('');
    this.run(this.api.rooms(this.capacity, this.type, this.projector), rooms => {
      this.rooms.set(rooms);
      this.rememberRooms(rooms);
    });
  }

  roomPage(room: Room) {
    this.selected.set(room);
    this.page.set('room');
    this.date = this.today;
    this.start = this.end = this.purpose = '';
    this.attendees = 1;
    this.notice.set('');
    this.loadSchedule();
  }

  loadSchedule() {
    this.schedule.set([]);
    this.error.set('');
    const room = this.selected();
    if (room && this.date) {
      this.run(this.api.schedule(room.id, this.date), rows => this.schedule.set(rows));
    }
  }

  createBooking() {
    const room = this.selected();
    const attendees = this.attendees;
    if (!room || attendees === null) return;
    this.notice.set('');
    this.error.set('');
    const minutes = (time: string) => Number(time.slice(0, 2)) * 60 + Number(time.slice(3, 5));
    const start = minutes(this.start);
    const end = minutes(this.end);
    if (!this.date || !this.start || !this.end || !this.purpose.trim() ||
        !Number.isInteger(attendees) || attendees < 1 || attendees > room.capacity ||
        start < 480 || end > 1260 || start % 15 !== 0 || end % 15 !== 0 ||
        end - start < 30 || end - start > 240) {
      this.error.set('Проверьте время, цель и количество участников.');
      return;
    }
    this.run(this.api.create({
      roomId: room.id, date: this.date, start: this.start, end: this.end,
      purpose: this.purpose.trim(), attendees
    }), booking => {
      this.notice.set('Бронь создана. Статус: ' + statuses[booking.status] + '.');
      this.loadSchedule();
    });
  }

  bookingsPage() {
    this.page.set('bookings');
    this.notice.set('');
    this.bookings.set([]);
    this.run(this.api.bookings(this.api.session()?.user.role === 'Admin'), rows => this.bookings.set(rows));
  }

  changeBooking(id: number, action: 'approve' | 'reject' | 'cancel') {
    this.notice.set('');
    this.run(this.api.changeBooking(id, action), booking => {
      this.bookings.update(rows => rows.map(row => row.id === id ? booking : row));
      this.notice.set('Статус изменён: ' + statuses[booking.status] + '.');
    });
  }

  private rememberRooms(rooms: Room[]) {
    const names = Object.fromEntries(rooms.map(room => [room.id, room.number]));
    this.roomNames.update(previous => ({ ...previous, ...names }));
  }

  private run<T>(request: Observable<T>, onSuccess: (value: T) => void, signingIn = false) {
    if (this.busy()) return;
    this.error.set('');
    this.busy.set(true);
    request.subscribe({
      next: value => {
        this.busy.set(false);
        onSuccess(value);
      },
      error: (error: HttpErrorResponse) => {
        this.busy.set(false);
        if (error.status === 401 && !signingIn) this.signOut();
        this.error.set(error.error?.detail || error.error?.title ||
          (error.status === 0 || error.status >= 500 ? 'Сервер недоступен. Попробуйте ещё раз.' : 'Запрос не выполнен.'));
      }
    });
  }
}

bootstrapApplication(BookingApp, { providers: [provideHttpClient()] }).catch(console.error);
