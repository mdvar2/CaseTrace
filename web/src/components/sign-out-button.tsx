"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";

export function SignOutButton() {
  const router = useRouter();
  return (
    <button
      type="button"
      onClick={async () => {
        await fetch("/auth/logout", { method: "POST" });
        router.push("/login");
        router.refresh();
      }}
      className="rounded-md border border-slate-600 px-3 py-1 text-xs text-slate-200 hover:border-cyan-500 hover:text-cyan-300 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-cyan-400"
    >
      Sign out
    </button>
  );
}

/** Same navy grid as the sign-in page, with the wordmark and Sign out on top. Purely presentational. */
export function AppShell({ children }: { children: React.ReactNode }) {
  return (
    <div
      className="min-h-screen bg-slate-950 text-slate-100"
      style={{
        backgroundImage:
          "linear-gradient(to right, rgb(148 163 184 / 0.06) 1px, transparent 1px), linear-gradient(to bottom, rgb(148 163 184 / 0.06) 1px, transparent 1px)",
        backgroundSize: "32px 32px",
      }}
    >
      <header className="border-b border-slate-800 bg-slate-950/70">
        <div className="mx-auto flex max-w-6xl items-center justify-between px-6 py-3">
          <Link
            href="/"
            className="rounded-sm font-mono text-xl font-bold tracking-tight text-slate-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-cyan-400"
          >
            Case<span className="text-cyan-400">Trace</span>
          </Link>
          <SignOutButton />
        </div>
      </header>
      {children}
    </div>
  );
}
