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
import { SignOutButton } from "@/components/sign-out-button";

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
    <main className="mx-auto max-w-3xl space-y-8 p-6">
      <header>
        <div className="flex items-center justify-between">
          <h1 className="text-3xl font-bold">CaseTrace</h1>
          <SignOutButton />
        </div>
        <p className="text-neutral-500">
          Build a case, link the evidence, and find where the stories do not match. Fictional and training cases only.
        </p>
      </header>

      <section className="space-y-2">
        <h2 className="text-lg font-semibold">New case</h2>
        <form onSubmit={form.handleSubmit((v) => create.mutate(v))} className="space-y-2">
          <input {...form.register("title")} placeholder="Case title" aria-label="Case title" className={inputClass} />
          {form.formState.errors.title && <p className="text-xs text-red-600">{form.formState.errors.title.message}</p>}
          <textarea {...form.register("summary")} placeholder="What happened? (optional)" aria-label="Case summary" className={inputClass} rows={2} />
          <button type="submit" disabled={create.isPending} className={buttonClass}>
            Create case
          </button>
          {create.error && <p role="alert" className="text-sm text-red-600">{create.error.message}</p>}
        </form>
      </section>

      <section className="space-y-2">
        <h2 className="text-lg font-semibold">Cases</h2>
        {cases.isPending && <p>Loading cases...</p>}
        {cases.isError && <p role="alert" className="text-red-600">{cases.error.message}</p>}
        {cases.data?.length === 0 && <p className="text-neutral-500">No cases yet.</p>}
        <ul className="space-y-2">
          {cases.data?.map((c) => (
            <li key={c.id}>
              <Link href={`/cases/${c.id}`} className="block rounded-md border border-neutral-300 p-3 hover:bg-neutral-50 dark:hover:bg-neutral-900">
                <span className="font-medium">{c.title}</span>
                <span className="block text-xs text-neutral-500">Opened {formatSast(c.createdAtUtc)}</span>
              </Link>
            </li>
          ))}
        </ul>
      </section>
    </main>
  );
}