import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { tap } from 'rxjs';

export const types = { Lecture: 'Лекционная', Computer: 'Компьютерный класс', Laboratory: 'Лаборатория', SportsHall: 'Спортзал' };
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
  status: keyof typeof statuses;
}

interface Session {
  token: string;
  user: { name: string; role: 'Teacher' };
}

interface Draft {
  roomId: number;
  date: string;
  start: string;
  end: string;
  purpose: string;
}

@Injectable({ providedIn: 'root' })
export class BookingApi {
  private http = inject(HttpClient);
  readonly session = signal<Session | null>(null);

  login(login: string, password: string) {
    return this.http.post<Session>('/api/auth/login', { login, password })
      .pipe(tap(session => this.session.set(session)));
  }

  rooms() {
    return this.http.get<Room[]>('/api/rooms', this.auth());
  }

  available(date: string, start: string, end: string, bookingId: number | null) {
    let params = new HttpParams({ fromObject: { date, start, end } });
    if (bookingId !== null) params = params.set('bookingId', bookingId);
    return this.http.get<Room[]>('/api/rooms/available', { ...this.auth(), params });
  }

  save(draft: Draft, bookingId: number | null) {
    return bookingId === null
      ? this.http.post<Booking>('/api/bookings', draft, this.auth())
      : this.http.put<Booking>(`/api/bookings/${bookingId}`, draft, this.auth());
  }

  bookings() {
    return this.http.get<Booking[]>('/api/bookings/my', this.auth());
  }

  delete(id: number) {
    return this.http.delete<void>(`/api/bookings/${id}`, this.auth());
  }

  private auth() {
    return { headers: new HttpHeaders({ Authorization: 'Bearer ' + this.session()?.token }) };
  }
}
