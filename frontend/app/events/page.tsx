"use client";

import { useEffect, useState, useCallback } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useAuth } from "@/lib/auth-context";
import { api, ApiError, type EventSummary } from "@/lib/api";
import { FormField, inputClass } from "@/components/FormField";

interface SeatRowInput {
  rowLabel: string;
  seatCount: number;
}

export default function EventsPage() {
  const { token, role, ready } = useAuth();
  const router = useRouter();

  const [events, setEvents] = useState<EventSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [showCreate, setShowCreate] = useState(false);
  const [name, setName] = useState("");
  const [venue, setVenue] = useState("");
  const [eventDate, setEventDate] = useState("");
  const [seatRows, setSeatRows] = useState<SeatRowInput[]>([{ rowLabel: "A", seatCount: 10 }]);
  const [creating, setCreating] = useState(false);
  const [createError, setCreateError] = useState<string | null>(null);

  const loadEvents = useCallback(async (t: string) => {
    setLoading(true);
    setError(null);
    try {
      setEvents(await api.getEvents(t));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Could not load events.");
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
    loadEvents(token);
  }, [ready, token, router, loadEvents]);

  function updateSeatRow(index: number, patch: Partial<SeatRowInput>) {
    setSeatRows((rows) => rows.map((r, i) => (i === index ? { ...r, ...patch } : r)));
  }

  async function handleCreate(e: React.FormEvent) {
    e.preventDefault();
    if (!token) return;
    setCreateError(null);
    setCreating(true);
    try {
      await api.createEvent(token, {
        name,
        venue,
        eventDateUtc: new Date(eventDate).toISOString(),
        seatRows,
      });
      setName("");
      setVenue("");
      setEventDate("");
      setSeatRows([{ rowLabel: "A", seatCount: 10 }]);
      setShowCreate(false);
      await loadEvents(token);
    } catch (err) {
      setCreateError(err instanceof ApiError ? err.message : "Could not create event.");
    } finally {
      setCreating(false);
    }
  }

  if (!ready || !token) return null;

  return (
    <div>
      <div className="flex items-center justify-between">
        <h1 className="font-display text-2xl font-700 text-ink">Events</h1>
        {role === "Organizer" && (
          <button
            onClick={() => setShowCreate((s) => !s)}
            className="rounded-card bg-accent px-3 py-1.5 text-sm font-medium text-bg transition-opacity hover:opacity-90"
          >
            {showCreate ? "Cancel" : "New event"}
          </button>
        )}
      </div>

      {showCreate && (
        <form
          onSubmit={handleCreate}
          className="mt-4 flex flex-col gap-4 rounded-card border border-border bg-surface p-5"
        >
          <FormField label="Event name">
            <input required value={name} onChange={(e) => setName(e.target.value)} className={inputClass} />
          </FormField>
          <FormField label="Venue">
            <input required value={venue} onChange={(e) => setVenue(e.target.value)} className={inputClass} />
          </FormField>
          <FormField label="Date and time">
            <input
              type="datetime-local"
              required
              value={eventDate}
              onChange={(e) => setEventDate(e.target.value)}
              className={inputClass}
            />
          </FormField>

          <div>
            <span className="text-sm text-dim">Seat rows</span>
            <div className="mt-1.5 flex flex-col gap-2">
              {seatRows.map((row, i) => (
                <div key={i} className="flex items-center gap-2">
                  <input
                    aria-label={`Row ${i + 1} label`}
                    value={row.rowLabel}
                    onChange={(e) => updateSeatRow(i, { rowLabel: e.target.value })}
                    className={`${inputClass} w-20`}
                    placeholder="A"
                  />
                  <input
                    aria-label={`Row ${i + 1} seat count`}
                    type="number"
                    min={1}
                    value={row.seatCount}
                    onChange={(e) => updateSeatRow(i, { seatCount: Number(e.target.value) })}
                    className={`${inputClass} w-24`}
                  />
                  <span className="text-sm text-dim">seats</span>
                  {seatRows.length > 1 && (
                    <button
                      type="button"
                      onClick={() => setSeatRows((rows) => rows.filter((_, idx) => idx !== i))}
                      className="text-sm text-dim hover:text-danger"
                    >
                      Remove
                    </button>
                  )}
                </div>
              ))}
            </div>
            <button
              type="button"
              onClick={() => setSeatRows((rows) => [...rows, { rowLabel: "", seatCount: 10 }])}
              className="mt-2 text-sm text-accent underline underline-offset-2"
            >
              Add row
            </button>
          </div>

          {createError && (
            <p role="alert" className="rounded-card border border-danger/40 bg-danger/10 px-3 py-2 text-sm text-danger">
              {createError}
            </p>
          )}

          <button
            type="submit"
            disabled={creating}
            className="self-start rounded-card bg-accent px-4 py-2 font-medium text-bg transition-opacity hover:opacity-90 disabled:opacity-50"
          >
            {creating ? "Creating..." : "Create event"}
          </button>
        </form>
      )}

      <div className="mt-6">
        {loading && <p className="text-sm text-dim">Loading events...</p>}
        {error && <p className="text-sm text-danger">{error}</p>}

        {!loading && !error && events.length === 0 && (
          <p className="rounded-card border border-border bg-surface p-6 text-sm text-dim">
            No events yet.
          </p>
        )}

        <div className="grid gap-3 sm:grid-cols-2">
          {events.map((ev) => (
            <Link
              key={ev.id}
              href={`/events/${ev.id}`}
              className="rounded-card border border-border bg-surface p-5 transition-colors hover:border-accent"
            >
              <h2 className="font-display text-lg font-700 text-ink">{ev.name}</h2>
              <p className="mt-1 text-sm text-dim">{ev.venue}</p>
              <p className="mt-1 text-sm text-dim">
                {new Date(ev.eventDateUtc).toLocaleString()}
              </p>
              <p className="mt-3 text-sm text-available">
                {ev.availableSeats} / {ev.totalSeats} seats available
              </p>
            </Link>
          ))}
        </div>
      </div>
    </div>
  );
}
