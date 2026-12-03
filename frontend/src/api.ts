import { HttpClient, HttpHeaders } from '@angular/common/http';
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
  attendees: number;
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

  rooms() {
    return this.http.get<Room[]>('/api/rooms', this.auth());
  }

  available(date: string, start: string, end: string) {
    return this.http.get<Room[]>('/api/rooms/available', {
      ...this.auth(), params: { date, start, end }
    });
  }

  create(draft: Draft) {
    return this.http.post<Booking>('/api/bookings', draft, this.auth());
  }

  bookings() {
    return this.http.get<Booking[]>('/api/bookings/my', this.auth());
  }

  cancel(id: number) {
    return this.http.post<Booking>(`/api/bookings/${id}/cancel`, null, this.auth());
  }

  private auth() {
    return { headers: new HttpHeaders({ Authorization: 'Bearer ' + this.session()?.token }) };
  }
}
