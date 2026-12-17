"use client";
"use no memo"; // React Hook Form keeps its own state; see case-forms.tsx.

import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation } from "@tanstack/react-query";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { AuthHero } from "./auth-hero";

const fieldClass =
  "w-full rounded-md border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100 placeholder:text-slate-500 focus:border-cyan-500 focus:outline-none focus:ring-2 focus:ring-cyan-500/60";
const linkClass =
  "font-medium text-cyan-400 underline underline-offset-2 hover:text-cyan-300 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-cyan-400 rounded-sm";

const authSchema = z.object({
  email: z.email("Enter a valid email address."),
  password: z.string().min(8, "Use at least 8 characters.").max(128),
});

export function AuthForm({ mode }: { mode: "login" | "register" }) {
  const router = useRouter();
  const form = useForm({ resolver: zodResolver(authSchema), defaultValues: { email: "", password: "" } });
  const submit = useMutation({
    mutationFn: async (v: z.output<typeof authSchema>) => {
      const res = await fetch(`/auth/${mode}`, {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify(v),
      });
      if (!res.ok) {
        const body = (await res.json().catch(() => null)) as { title?: string } | null;
        throw new Error(body?.title ?? "Something went wrong. Please try again.");
      }
    },
    onSuccess: () => {
      router.push("/");
      router.refresh();
    },
  });
  const errors = form.formState.errors;
  const isLogin = mode === "login";

  return (
    <div
      className="min-h-screen bg-slate-950 text-slate-100"
      style={{
        backgroundImage:
          "linear-gradient(to right, rgb(148 163 184 / 0.06) 1px, transparent 1px), linear-gradient(to bottom, rgb(148 163 184 / 0.06) 1px, transparent 1px)",
        backgroundSize: "32px 32px",
      }}
    >
      <main className="mx-auto grid min-h-screen max-w-6xl items-center gap-12 px-6 py-12 md:grid-cols-2">
        <div className="order-2 md:order-1">
          <AuthHero />
        </div>
        <section className="order-1 w-full max-w-sm justify-self-center rounded-xl border border-slate-700 bg-slate-900/80 p-8 shadow-xl md:order-2">
          <header className="mb-6">
            <h1 className="text-2xl font-semibold text-slate-50">{isLogin ? "Sign in" : "Create an account"}</h1>
            <p className="mt-1 text-sm text-slate-400">Open your case files.</p>
          </header>
          <form onSubmit={form.handleSubmit((v) => submit.mutate(v))} className="space-y-4">
            <div className="space-y-1">
              <label htmlFor="auth-email" className="block text-sm font-medium text-slate-300">
                Email
              </label>
              <input
                {...form.register("email")}
                id="auth-email"
                type="email"
                autoComplete="email"
                placeholder="you@example.com"
                className={fieldClass}
              />
              {errors.email && <p className="text-xs text-red-400">{errors.email.message}</p>}
            </div>
            <div className="space-y-1">
              <label htmlFor="auth-password" className="block text-sm font-medium text-slate-300">
                Password
              </label>
              <input
                {...form.register("password")}
                id="auth-password"
                type="password"
                autoComplete={isLogin ? "current-password" : "new-password"}
                placeholder="At least 8 characters"
                className={fieldClass}
              />
              {errors.password && <p className="text-xs text-red-400">{errors.password.message}</p>}
            </div>
            <button
              type="submit"
              disabled={submit.isPending}
              className="w-full rounded-md bg-cyan-500 px-3 py-2 text-sm font-semibold text-slate-950 hover:bg-cyan-400 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-cyan-300 focus-visible:ring-offset-2 focus-visible:ring-offset-slate-900 disabled:opacity-50"
            >
              {isLogin ? "Sign in" : "Create account"}
            </button>
            {submit.error && <p role="alert" className="text-sm text-red-400">{submit.error.message}</p>}
          </form>
          <p className="mt-6 text-sm text-slate-400">
            {isLogin ? (
              <>No account yet? <Link href="/register" className={linkClass}>Create one</Link></>
            ) : (
              <>Already have an account? <Link href="/login" className={linkClass}>Sign in</Link></>
            )}
          </p>
        </section>
      </main>
    </div>
  );
}
