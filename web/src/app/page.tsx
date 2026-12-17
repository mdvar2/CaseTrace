"use client";
"use no memo"; // React Hook Form keeps its own state; the React Compiler's memoising showed stale errors and values.

import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery } from "@tanstack/react-query";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { buttonClass, inputClass } from "@/components/case-forms";
import { api, problem } from "@/lib/api";
import { formatSast } from "@/lib/time";
import { AppShell } from "@/components/sign-out-button";

const sectionHeading = "text-xs font-semibold uppercase tracking-widest text-slate-400";

const caseSchema = z.object({
  title: z.string().trim().min(1, "Give the case a title.").max(200),
  summary: z.string().max(4000),
});

export default function Home() {
  const router = useRouter();
  const cases = useQuery({
    queryKey: ["cases"],
    queryFn: async () => {
      const { data, error } = await api.GET("/api/v1/cases");
      if (error || !data) throw problem(error);
      return data;
    },
  });

  const form = useForm({ resolver: zodResolver(caseSchema), defaultValues: { title: "", summary: "" } });
  const create = useMutation({
    mutationFn: async (v: z.output<typeof caseSchema>) => {
      const { data, error } = await api.POST("/api/v1/cases", {
        body: { title: v.title, summary: v.summary || null },
      });
      if (error || !data) throw problem(error);
      return data;
    },
    onSuccess: (created) => router.push(`/cases/${created.id}`),
  });

  return (
    <AppShell>
      <main className="mx-auto max-w-3xl space-y-8 p-6">
        <header>
          <h1 className="sr-only">CaseTrace</h1>
          <p className="text-slate-400">
            Build a case, link the evidence, and find where the stories do not match. Fictional and training cases only.
          </p>
        </header>

        <section className="space-y-3 rounded-xl border border-slate-700 bg-slate-900/80 p-5">
          <h2 className={sectionHeading}>New case</h2>
          <form onSubmit={form.handleSubmit((v) => create.mutate(v))} className="space-y-2">
            <input {...form.register("title")} placeholder="Case title" aria-label="Case title" className={inputClass} />
            {form.formState.errors.title && <p className="text-xs text-red-400">{form.formState.errors.title.message}</p>}
            <textarea {...form.register("summary")} placeholder="What happened? (optional)" aria-label="Case summary" className={inputClass} rows={2} />
            <button type="submit" disabled={create.isPending} className={buttonClass}>
              Create case
            </button>
            {create.error && <p role="alert" className="text-sm text-red-400">{create.error.message}</p>}
          </form>
        </section>

        <section className="space-y-3">
          <h2 className={sectionHeading}>Cases</h2>
          {cases.isPending && <p className="text-slate-400">Loading cases...</p>}
          {cases.isError && <p role="alert" className="text-red-400">{cases.error.message}</p>}
          {cases.data?.length === 0 && <p className="text-slate-400">No cases yet.</p>}
          <ul className="space-y-3">
            {cases.data?.map((c) => (
              <li key={c.id}>
                <Link
                  href={`/cases/${c.id}`}
                  className="block rounded-xl border border-l-4 border-slate-700 border-l-cyan-500 bg-slate-900/80 p-4 hover:bg-slate-800/80 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-cyan-400"
                >
                  <span className="font-bold text-slate-50">{c.title}</span>
                  {c.summary && <span className="mt-1 block text-sm text-slate-400">{c.summary}</span>}
                  <span className="mt-2 block font-mono text-xs text-slate-500">Opened {formatSast(c.createdAtUtc)}</span>
                </Link>
              </li>
            ))}
          </ul>
        </section>
      </main>
    </AppShell>
  );
}
