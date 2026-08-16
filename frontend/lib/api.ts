// Thin typed client for the Event Booking API. Every shape here matches the
// backend DTOs exactly (see EventBookingPlatform.Api/DTOs) — nothing added,
// nothing renamed.

const API_URL = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5000";

export type UserRole = "Organizer" | "Attendee";
export type SeatStatus = "Available" | "Held" | "Booked";
export type BookingStatus = "Hold" | "Confirmed" | "Expired" | "Cancelled";

export interface AuthResponse {
  token: string;
  expiresAtUtc: string;
  userId: string;
  name: string;
  role: UserRole;
}

export interface EventSummary {
  id: string;
  name: string;
  venue: string;
  eventDateUtc: string;
  totalSeats: number;
  availableSeats: number;
}

export interface SeatResponse {
  id: string;
  rowLabel: string;
  seatNumber: number;
  status: SeatStatus;
  holdExpiresAtUtc: string | null;
}

export interface EventDetail extends EventSummary {
  seats: SeatResponse[];
}

export interface BookingResponse {
  id: string;
  seatId: string;
  seatLabel: string;
  eventId: string;
  eventName: string;
  status: BookingStatus;
  createdAtUtc: string;
  holdExpiresAtUtc: string | null;
  confirmedAtUtc: string | null;
}

export class ApiError extends Error {
  constructor(public status: number, message: string) {
    super(message);
  }
}

async function request<T>(
  path: string,
  options: { method?: string; body?: unknown; token?: string | null } = {}
): Promise<T> {
  const res = await fetch(`${API_URL}${path}`, {
    method: options.method ?? "GET",
    headers: {
      "Content-Type": "application/json",
      ...(options.token ? { Authorization: `Bearer ${options.token}` } : {}),
    },
    body: options.body ? JSON.stringify(options.body) : undefined,
  });

  if (!res.ok) {
    // The backend's ExceptionHandlingMiddleware always returns { message }
    // on errors — surface that directly rather than a generic "request failed".
    let message = `Request failed with status ${res.status}`;
    try {
      const problem = await res.json();
      message = problem.message ?? message;
    } catch {
      // Response wasn't JSON — fall back to the generic message above.
    }
    throw new ApiError(res.status, message);
  }

  if (res.status === 204) return undefined as T;
  return (await res.json()) as T;
}

export const api = {
  register: (body: { name: string; email: string; password: string; role: UserRole }) =>
    request<AuthResponse>("/api/auth/register", { method: "POST", body }),

  login: (body: { email: string; password: string }) =>
    request<AuthResponse>("/api/auth/login", { method: "POST", body }),

  getEvents: (token: string) => request<EventSummary[]>("/api/events", { token }),

  getEvent: (eventId: string, token: string) =>
    request<EventDetail>(`/api/events/${eventId}`, { token }),

  createEvent: (
    token: string,
    body: {
      name: string;
      venue: string;
      eventDateUtc: string;
      seatRows: { rowLabel: string; seatCount: number }[];
    }
  ) => request<EventSummary>("/api/events", { method: "POST", body, token }),

  holdSeat: (token: string, seatId: string) =>
    request<BookingResponse>("/api/bookings/hold", { method: "POST", body: { seatId }, token }),

  confirmBooking: (token: string, bookingId: string) =>
    request<BookingResponse>(`/api/bookings/${bookingId}/confirm`, { method: "POST", token }),

  getMyBookings: (token: string) => request<BookingResponse[]>("/api/bookings/mine", { token }),
};
