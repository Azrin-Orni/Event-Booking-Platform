"use client";

import { createContext, useContext, useEffect, useState, useCallback } from "react";
import { api, type AuthResponse, type UserRole } from "./api";

interface AuthState {
  token: string | null;
  userId: string | null;
  name: string | null;
  role: UserRole | null;
}

interface AuthContextValue extends AuthState {
  ready: boolean;
  login: (email: string, password: string) => Promise<void>;
  register: (name: string, email: string, password: string, role: UserRole) => Promise<void>;
  logout: () => void;
}

const STORAGE_KEY = "event-booking-auth";

const AuthContext = createContext<AuthContextValue | null>(null);

function persist(auth: AuthResponse) {
  localStorage.setItem(
    STORAGE_KEY,
    JSON.stringify({ token: auth.token, userId: auth.userId, name: auth.name, role: auth.role })
  );
}

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [state, setState] = useState<AuthState>({ token: null, userId: null, name: null, role: null });
  const [ready, setReady] = useState(false);

  useEffect(() => {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (raw) {
      try {
        setState(JSON.parse(raw));
      } catch {
        localStorage.removeItem(STORAGE_KEY);
      }
    }
    setReady(true);
  }, []);

  const login = useCallback(async (email: string, password: string) => {
    const auth = await api.login({ email, password });
    persist(auth);
    setState({ token: auth.token, userId: auth.userId, name: auth.name, role: auth.role });
  }, []);

  const register = useCallback(
    async (name: string, email: string, password: string, role: UserRole) => {
      const auth = await api.register({ name, email, password, role });
      persist(auth);
      setState({ token: auth.token, userId: auth.userId, name: auth.name, role: auth.role });
    },
    []
  );

  const logout = useCallback(() => {
    localStorage.removeItem(STORAGE_KEY);
    setState({ token: null, userId: null, name: null, role: null });
  }, []);

  return (
    <AuthContext.Provider value={{ ...state, ready, login, register, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used within AuthProvider");
  return ctx;
}
