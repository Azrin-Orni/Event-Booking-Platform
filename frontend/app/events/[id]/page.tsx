"use client";

import { useEffect, useState, useCallback } from "react";
import { useParams, useRouter } from "next/navigation";
import { useAuth } from "@/lib/auth-context";
import { api, ApiError, type EventDetail, type BookingResponse, type SeatResponse } from "@/lib/api";

const STATUS_STYLES: Record<SeatResponse["status"], string> = {
  Available: "border-available/50 bg-available/10 text-available hover:bg-available/20",
  Held: "border-held/50 bg-held/10 text-held cursor-not-allowed",
  Booked: "border-booked/50 bg-booked/10 text-booked cursor-not-allowed",
};

export default function EventDetailPage() {
  const { id } = useParams<{ id: string }>();
  const { token, role, ready } = useAuth();
  const router = useRouter();

  const [event, setEvent] = useState<EventDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [activeHold, setActiveHold] = useState<BookingResponse | null>(null);
  const [holdingSeatId, setHoldingSeatId] = useState<string | null>(null);
  const [confirming, setConfirming] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);

  const loadEvent = useCallback(
    async (t: string) => {
      setLoading(true);
      setError(null);
      try {
        setEvent(await api.getEvent(id, t));
      } catch (err) {
        setError(err instanceof ApiError ? err.message : "Could not load this event.");
      } finally {
        setLoading(false);
      }
    },
    [id]
  );

  useEffect(() => {
    if (!ready) return;
    if (!token) {
      router.replace("/login");
      return;
    }
    loadEvent(token);
  }, [ready, token, router, loadEvent]);

  async function handleHold(seatId: string) {
    if (!token) return;
    setActionError(null);
    setHoldingSeatId(seatId);
    try {
      const booking = await api.holdSeat(token, seatId);
      setActiveHold(booking);
      await loadEvent(token);
    } catch (err) {
      // A 409 here is the concurrency guarantee in action: someone else's
      // request won the race for this exact seat.
      setActionError(err instanceof ApiError ? err.message : "Could not hold this seat.");
    } finally {
      setHoldingSeatId(null);
    }
  }

  async function handleConfirm() {
    if (!token || !activeHold) return;
    setActionError(null);
    setConfirming(true);
    try {
      await api.confirmBooking(token, activeHold.id);
      setActiveHold(null);
      await loadEvent(token);
    } catch (err) {
      setActionError(err instanceof ApiError ? err.message : "Could not confirm this booking.");
    } finally {
      setConfirming(false);
    }
  }

  if (!ready || !token || loading) {
    return <p className="text-sm text-dim">Loading...</p>;
  }

  if (error || !event) {
    return <p className="text-sm text-danger">{error ?? "Event not found."}</p>;
  }

  const seatsByRow = event.seats.reduce<Record<string, SeatResponse[]>>((acc, seat) => {
    (acc[seat.rowLabel] ??= []).push(seat);
    return acc;
  }, {});
  const rowLabels = Object.keys(seatsByRow).sort();

  return (
    <div>
      <h1 className="font-display text-2xl font-700 text-ink">{event.name}</h1>
      <p className="mt-1 text-sm text-dim">
        {event.venue} &middot; {new Date(event.eventDateUtc).toLocaleString()}
      </p>

      {activeHold && (
        <div className="mt-4 flex items-center justify-between rounded-card border border-held/50 bg-held/10 px-4 py-3">
          <div>
            <p className="text-sm text-ink">
              Holding seat <span className="font-medium">{activeHold.seatLabel}</span> until{" "}
              {activeHold.holdExpiresAtUtc
                ? new Date(activeHold.holdExpiresAtUtc).toLocaleTimeString()
                : "?"}
            </p>
            <p className="text-xs text-dim">Confirm before the hold expires or the seat is released.</p>
          </div>
          <button
            onClick={handleConfirm}
            disabled={confirming}
            className="rounded-card bg-accent px-3 py-1.5 text-sm font-medium text-bg transition-opacity hover:opacity-90 disabled:opacity-50"
          >
            {confirming ? "Confirming..." : "Confirm booking"}
          </button>
        </div>
      )}

      {actionError && (
        <p role="alert" className="mt-4 rounded-card border border-danger/40 bg-danger/10 px-3 py-2 text-sm text-danger">
          {actionError}
        </p>
      )}

      <div className="mt-6 rounded-card border border-border bg-surface p-6">
        <div className="mb-4 flex justify-center">
          <div className="rounded-full border border-border px-6 py-1 text-xs uppercase tracking-widest text-dim">
            Stage
          </div>
        </div>

        <div className="flex flex-col gap-3">
          {rowLabels.map((rowLabel) => (
            <div key={rowLabel} className="flex items-center gap-3">
              <span className="w-5 text-xs text-dim">{rowLabel}</span>
              <div className="flex flex-wrap gap-1.5">
                {seatsByRow[rowLabel]
                  .sort((a, b) => a.seatNumber - b.seatNumber)
                  .map((seat) => {
                    const isAttendee = role === "Attendee";
                    const isAvailable = seat.status === "Available";
                    const clickable = isAttendee && isAvailable && !activeHold;
                    return (
                      <button
                        key={seat.id}
                        disabled={!clickable || holdingSeatId === seat.id}
                        onClick={() => handleHold(seat.id)}
                        title={`${rowLabel}${seat.seatNumber} \u2014 ${seat.status}`}
                        className={`flex h-8 w-8 items-center justify-center rounded-md border text-[11px] transition-colors ${
                          STATUS_STYLES[seat.status]
                        } ${!clickable ? "opacity-70" : ""} ${
                          holdingSeatId === seat.id ? "animate-pulse" : ""
                        }`}
                      >
                        {seat.seatNumber}
                      </button>
                    );
                  })}
              </div>
            </div>
          ))}
        </div>

        <div className="mt-6 flex flex-wrap gap-4 border-t border-border pt-4 text-xs text-dim">
          <Legend swatch="bg-available" label="Available" />
          <Legend swatch="bg-held" label="Held" />
          <Legend swatch="bg-booked" label="Booked" />
        </div>
      </div>
    </div>
  );
}

function Legend({ swatch, label }: { swatch: string; label: string }) {
  return (
    <span className="flex items-center gap-1.5">
      <span className={`h-2.5 w-2.5 rounded-sm ${swatch}`} />
      {label}
    </span>
  );
}
