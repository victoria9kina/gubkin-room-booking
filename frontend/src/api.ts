import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { tap } from 'rxjs';

export const roles = { Student: 'Студент', Teacher: 'Преподаватель', Admin: 'Администратор' };
export const types = { Lecture: 'Лекционная', Computer: 'Компьютерный класс', Laboratory: 'Лаборатория' };
export const statuses = {
  Pending: 'На рассмотрении', Approved: 'Подтверждена', Rejected: 'Отклонена', Cancelled: 'Отменена'
};

export interface Room {
  id: number;
  number: string;
  building: string;
  floor: number;
  capacity: number;
  type: keyof typeof types;
  hasProjector: boolean;
}

export interface Booking {
  id: number;
  roomId: number;
  date: string;
  start: string;
  end: string;
  purpose: string;
  attendees: number;
  status: keyof typeof statuses;
}

interface Session {
  token: string;
  user: { name: string; role: keyof typeof roles };
}

interface Draft {
  roomId: number;
  date: string;
  start: string;
  end: string;
  purpose: string;
  attendees: number;
}

@Injectable({ providedIn: 'root' })
export class BookingApi {
  private http = inject(HttpClient);
  readonly session = signal<Session | null>(null);

  login(login: string, password: string) {
    return this.http.post<Session>('/api/auth/login', { login, password })
      .pipe(tap(session => this.session.set(session)));
  }

  rooms(capacity: number | null = null, type = '', projector = '') {
    let params = new HttpParams();
    if (capacity !== null) params = params.set('minCapacity', capacity);
    if (type) params = params.set('type', type);
    if (projector) params = params.set('projector', projector);
    return this.http.get<Room[]>('/api/rooms', { ...this.auth(), params });
  }

  schedule(roomId: number, date: string) {
    return this.http.get<Booking[]>(`/api/rooms/${roomId}/schedule`, { ...this.auth(), params: { date } });
  }

  create(draft: Draft) {
    return this.http.post<Booking>('/api/bookings', draft, this.auth());
  }

  bookings(admin: boolean) {
    return this.http.get<Booking[]>(admin ? '/api/bookings' : '/api/bookings/my', this.auth());
  }

  changeBooking(id: number, action: 'approve' | 'reject' | 'cancel') {
    return this.http.post<Booking>(`/api/bookings/${id}/${action}`, null, this.auth());
  }

  private auth() {
    return { headers: new HttpHeaders({ Authorization: 'Bearer ' + this.session()?.token }) };
  }
}
