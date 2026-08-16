"use client";

import { useEffect, useState, useCallback } from "react";
import { useRouter } from "next/navigation";
import { useAuth } from "@/lib/auth-context";
import { api, ApiError, type BookingResponse } from "@/lib/api";

const STATUS_COLOR: Record<BookingResponse["status"], string> = {
  Hold: "text-held",
  Confirmed: "text-available",
  Expired: "text-dim",
  Cancelled: "text-dim",
};

export default function BookingsPage() {
  const { token, role, ready } = useAuth();
  const router = useRouter();

  const [bookings, setBookings] = useState<BookingResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [confirmingId, setConfirmingId] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const loadBookings = useCallback(async (t: string) => {
    setLoading(true);
    setError(null);
    try {
      setBookings(await api.getMyBookings(t));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not load your bookings.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    if (!ready) return;
    if (!token) {
      router.replace("/login");
      return;
    }
    if (role !== "Attendee") {
      router.replace("/events");
      return;
    }
    loadBookings(token);
  }, [ready, token, role, router, loadBookings]);

  async function handleConfirm(bookingId: string) {
    if (!token) return;
    setActionError(null);
    setConfirmingId(bookingId);
    try {
      await api.confirmBooking(token, bookingId);
      await loadBookings(token);
    } catch (err) {
      setActionError(err instanceof ApiError ? err.message : "Could not confirm this booking.");
    } finally {
      setConfirmingId(null);
    }
  }

  if (!ready || !token) return null;

  return (
    <div>
      <h1 className="font-display text-2xl font-700 text-ink">My bookings</h1>

      {actionError && (
        <p role="alert" className="mt-4 rounded-card border border-danger/40 bg-danger/10 px-3 py-2 text-sm text-danger">
          {actionError}
        </p>
      )}

      <div className="mt-6">
        {loading && <p className="text-sm text-dim">Loading...</p>}
        {error && <p className="text-sm text-danger">{error}</p>}

        {!loading && !error && bookings.length === 0 && (
          <p className="rounded-card border border-border bg-surface p-6 text-sm text-dim">
            No bookings yet \u2014 hold a seat from an event page to get started.
          </p>
        )}

        <div className="flex flex-col gap-2">
          {bookings.map((b) => (
            <div
              key={b.id}
              className="flex items-center justify-between rounded-card border border-border bg-surface p-4"
            >
              <div>
                <p className="text-ink">
                  {b.eventName} <span className="text-dim">&middot; seat {b.seatLabel}</span>
                </p>
                <p className={`text-sm ${STATUS_COLOR[b.status]}`}>
                  {b.status}
                  {b.status === "Hold" && b.holdExpiresAtUtc && (
                    <span className="text-dim"> until {new Date(b.holdExpiresAtUtc).toLocaleTimeString()}</span>
                  )}
                </p>
              </div>
              {b.status === "Hold" && (
                <button
                  onClick={() => handleConfirm(b.id)}
                  disabled={confirmingId === b.id}
                  className="rounded-card bg-accent px-3 py-1.5 text-sm font-medium text-bg transition-opacity hover:opacity-90 disabled:opacity-50"
                >
                  {confirmingId === b.id ? "Confirming..." : "Confirm"}
                </button>
              )}
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
