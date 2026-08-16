"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useAuth } from "@/lib/auth-context";

export default function NavBar() {
  const { token, name, role, logout, ready } = useAuth();
  const pathname = usePathname();
  const router = useRouter();

  function handleLogout() {
    logout();
    router.push("/login");
  }

  const linkClass = (href: string) =>
    `text-sm transition-colors ${
      pathname === href ? "text-ink" : "text-dim hover:text-ink"
    }`;

  return (
    <header className="border-b border-border">
      <div className="mx-auto flex max-w-5xl items-center justify-between px-4 py-4 sm:px-6">
        <Link href="/events" className="font-display text-lg font-700 tracking-tight text-ink">
          Event Booking
        </Link>

        {ready && token && (
          <nav className="flex items-center gap-6">
            <Link href="/events" className={linkClass("/events")}>
              Events
            </Link>
            {role === "Attendee" && (
              <Link href="/bookings" className={linkClass("/bookings")}>
                My bookings
              </Link>
            )}
            <span className="text-sm text-dim">
              {name} <span className="text-border">&middot;</span> {role}
            </span>
            <button
              onClick={handleLogout}
              className="rounded-card border border-border px-3 py-1.5 text-sm text-dim transition-colors hover:border-accent hover:text-ink"
            >
              Log out
            </button>
          </nav>
        )}

        {ready && !token && (
          <nav className="flex items-center gap-4">
            <Link href="/login" className={linkClass("/login")}>
              Log in
            </Link>
            <Link
              href="/register"
              className="rounded-card bg-accent px-3 py-1.5 text-sm font-medium text-bg transition-opacity hover:opacity-90"
            >
              Register
            </Link>
          </nav>
        )}
      </div>
    </header>
  );
}
