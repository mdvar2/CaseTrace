"use client";
"use no memo"; // React Hook Form keeps its own state; see case-forms.tsx.

import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation } from "@tanstack/react-query";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { buttonClass, inputClass } from "./case-forms";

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
    <main className="mx-auto max-w-sm space-y-6 p-6">
      <header>
        <h1 className="text-3xl font-bold">CaseTrace</h1>
        <p className="text-neutral-500">{isLogin ? "Sign in to your cases." : "Create an account."}</p>
      </header>
      <form onSubmit={form.handleSubmit((v) => submit.mutate(v))} className="space-y-2">
        <input {...form.register("email")} type="email" autoComplete="email" placeholder="Email" aria-label="Email" className={inputClass} />
        {errors.email && <p className="text-xs text-red-600">{errors.email.message}</p>}
        <input
          {...form.register("password")}
          type="password"
          autoComplete={isLogin ? "current-password" : "new-password"}
          placeholder="Password (at least 8 characters)"
          aria-label="Password"
          className={inputClass}
        />
        {errors.password && <p className="text-xs text-red-600">{errors.password.message}</p>}
        <button type="submit" disabled={submit.isPending} className={buttonClass}>
          {isLogin ? "Sign in" : "Create account"}
        </button>
        {submit.error && <p role="alert" className="text-sm text-red-600">{submit.error.message}</p>}
      </form>
      <p className="text-sm">
        {isLogin ? (
          <>No account yet? <Link href="/register" className="underline">Create one</Link></>
        ) : (
          <>Already have an account? <Link href="/login" className="underline">Sign in</Link></>
        )}
      </p>
    </main>
  );
}