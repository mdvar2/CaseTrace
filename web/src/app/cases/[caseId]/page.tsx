"use client";

import { useQuery } from "@tanstack/react-query";
import Link from "next/link";
import { useParams } from "next/navigation";
import { CaseAnalysis } from "@/components/case-analysis";
import {
  AddEvidenceForm,
  AddLocationForm,
  AddPlacementForm,
  AddSuspectForm,
  kindLabel,
  LinkEvidenceForm,
  sourceLabel,
  WithdrawEvidenceButton,
  DeleteCaseButton,
  WithdrawPlacementButton,
  RenameButton,
} from "@/components/case-forms";
import { api, problem } from "@/lib/api";
import { formatSast, formatSastTime } from "@/lib/time";
import { AppShell } from "@/components/sign-out-button";

const sectionHeading = "text-xs font-semibold uppercase tracking-widest text-slate-400";
const cardClass = "space-y-3 rounded-xl border border-slate-700 bg-slate-900/80 p-5";
const linkClass =
  "rounded-sm text-cyan-400 underline underline-offset-2 hover:text-cyan-300 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-cyan-400";

const kindBadge: Record<string, string> = {
  Cctv: "bg-blue-500/15 text-blue-300 ring-blue-500/40",
  Forensic: "bg-violet-500/15 text-violet-300 ring-violet-500/40",
  Digital: "bg-teal-500/15 text-teal-300 ring-teal-500/40",
  Physical: "bg-amber-500/15 text-amber-300 ring-amber-500/40",
  WitnessStatement: "bg-orange-500/15 text-orange-300 ring-orange-500/40",
  Observation: "bg-slate-500/20 text-slate-300 ring-slate-500/40",
};

export default function CasePage() {
  const { caseId } = useParams<{ caseId: string }>();

  const details = useQuery({
    queryKey: ["case", caseId],
    queryFn: async () => {
      const { data, error } = await api.GET("/api/v1/cases/{caseId}", { params: { path: { caseId } } });
      if (error || !data) throw problem(error);
      return data;
    },
  });

  const analysis = useQuery({
    queryKey: ["analysis", caseId],
    queryFn: async () => {
      const { data, error } = await api.GET("/api/v1/cases/{caseId}/analysis", { params: { path: { caseId } } });
      if (error || !data) throw problem(error);
      return data;
    },
  });

  if (details.isPending)
    return (
      <AppShell>
        <main className="mx-auto max-w-6xl p-6 text-slate-400">Loading case...</main>
      </AppShell>
    );
  if (details.isError)
    return (
      <AppShell>
        <main className="mx-auto max-w-6xl space-y-2 p-6">
          <p role="alert" className="text-red-400">{details.error.message}</p>
          <Link href="/" className={linkClass}>Back to cases</Link>
        </main>
      </AppShell>
    );

  const c = details.data;
  const suspectName = new Map(c.suspects.map((s) => [s.id, s.name]));
  const locationName = new Map(c.locations.map((l) => [l.id, l.name]));
  const withdrawnEvidence = new Set(c.evidence.filter((e) => e.isWithdrawn).map((e) => e.id));
  const contradictionCount = analysis.data?.contradictions.length;
  const stats = [
    { label: "Suspects", value: c.suspects.length, alert: false },
    { label: "Evidence", value: c.evidence.filter((e) => !e.isWithdrawn).length, alert: false },
    { label: "Contradictions", value: contradictionCount ?? "-", alert: (contradictionCount ?? 0) > 0 },
    { label: "Top suspect", value: analysis.data?.scores.find((s) => s.rank === 1)?.suspectName ?? "-", alert: false },
  ];

  return (
    <AppShell>
      <main className="mx-auto max-w-6xl space-y-6 p-6">
        <header className="space-y-3">
          <Link href="/" className={`text-sm ${linkClass}`}>All cases</Link>
          <div className="flex flex-wrap items-start justify-between gap-3">
            <div>
              <h1 className="text-3xl font-bold text-slate-50">{c.case.title}</h1>
              {c.case.summary && <p className="text-slate-400">{c.case.summary}</p>}
              <p className="font-mono text-xs text-slate-500">Opened {formatSast(c.case.createdAtUtc)}</p>
            </div>
            <DeleteCaseButton caseId={caseId} />
          </div>
          <dl className="grid grid-cols-2 gap-3 sm:grid-cols-4">
            {stats.map((t) => (
              <div
                key={t.label}
                className={`rounded-xl border p-3 ${t.alert ? "border-red-500/60 bg-red-950/40" : "border-slate-700 bg-slate-900/80"}`}
              >
                <dt className={`text-[10px] font-semibold uppercase tracking-widest ${t.alert ? "text-red-300" : "text-slate-400"}`}>{t.label}</dt>
                <dd className={`mt-1 truncate font-mono text-xl font-bold ${t.alert ? "text-red-200" : "text-slate-50"}`}>{t.value}</dd>
              </div>
            ))}
          </dl>
        </header>

        <div className="grid gap-6 lg:grid-cols-2">
          <div className="lg:sticky lg:top-6 lg:self-start">
            {analysis.isPending && <p className="text-slate-400">Analysing...</p>}
            {analysis.isError && <p role="alert" className="text-red-400">{analysis.error.message}</p>}
            {analysis.data && <CaseAnalysis analysis={analysis.data} />}
          </div>

          <div className="space-y-8">
            <section className={cardClass}>
              <h2 className={sectionHeading}>Suspects</h2>
              <ul className="space-y-1 text-sm">
                {c.suspects.map((s) => (
                  <li key={s.id}>
                    <strong className="text-slate-50">{s.name}</strong>
                    {s.description && <span className="text-slate-400"> - {s.description}</span>}
                    <RenameButton caseId={caseId} kind="suspect" id={s.id} currentName={s.name} />
                  </li>
                ))}
              </ul>
              <AddSuspectForm caseId={caseId} />
            </section>

            <section className={cardClass}>
              <h2 className={sectionHeading}>Locations</h2>
              <ul className="space-y-1 text-sm">
                {c.locations.map((l) => (
                  <li key={l.id}>
                    {l.name}
                    <RenameButton caseId={caseId} kind="location" id={l.id} currentName={l.name} />
                  </li>
                ))}
              </ul>
              <AddLocationForm caseId={caseId} />
            </section>

            <section className={cardClass}>
              <h2 className={sectionHeading}>Evidence and statements</h2>
              <p className="text-xs text-slate-400">Made a mistake? Withdraw it and add the correct one. Withdrawn items stay on record, but the analysis ignores them.</p>
              <ul className="space-y-3">
                {c.evidence.map((e) => (
                  <li key={e.id} className={`rounded-md border border-slate-700 bg-slate-950/60 p-3 text-sm ${e.isWithdrawn ? "opacity-50" : ""}`}>
                    <div className="flex items-start justify-between gap-2">
                      <div>
                        <span className={`inline-block rounded px-1.5 py-0.5 text-[10px] font-semibold uppercase tracking-wide ring-1 ring-inset ${kindBadge[e.kind] ?? kindBadge.Observation}`}>
                          {kindLabel[e.kind] ?? e.kind}
                        </span>
                        <p className={`mt-1 ${e.isWithdrawn ? "line-through" : "font-medium text-slate-50"}`}>{e.label}</p>
                        {e.details && <p className="text-slate-400">{e.details}</p>}
                      </div>
                      {e.isWithdrawn ? (
                        <span className="text-xs font-medium text-slate-300">Withdrawn</span>
                      ) : (
                        <WithdrawEvidenceButton caseId={caseId} evidenceId={e.id} />
                      )}
                    </div>
                    {e.links.length > 0 && (
                      <ul className="mt-1 text-xs text-slate-300">
                        {e.links.map((l) => (
                          <li key={l.id}>
                            {l.type} {suspectName.get(l.suspectId) ?? "unknown suspect"}
                          </li>
                        ))}
                      </ul>
                    )}
                    {!e.isWithdrawn && c.suspects.length > 0 && (
                      <div className="mt-2">
                        <LinkEvidenceForm caseId={caseId} evidenceId={e.id} suspects={c.suspects} />
                      </div>
                    )}
                  </li>
                ))}
              </ul>
              <AddEvidenceForm caseId={caseId} />
            </section>

            <section className={cardClass}>
              <h2 className={sectionHeading}>Timeline (placements)</h2>
              <p className="text-xs text-slate-400">Made a mistake? Withdraw it and add the correct one. Withdrawn items stay on record, but the analysis ignores them.</p>
              <ul className="space-y-1 text-sm">
                {c.placements.map((p) => {
                  const withdrawn = p.isWithdrawn || (p.evidenceId != null && withdrawnEvidence.has(p.evidenceId));
                  return (
                    <li key={p.id} className={withdrawn ? "line-through opacity-50" : ""}>
                      <strong className="text-slate-50">{suspectName.get(p.suspectId)}</strong> at {locationName.get(p.locationId)},{" "}
                      <span className="font-mono text-xs">{formatSast(p.startUtc)} to {formatSastTime(p.endUtc)}</span>{" "}
                      <span className="text-slate-400">({sourceLabel[p.source] ?? p.source})</span>
                      {!withdrawn && <WithdrawPlacementButton caseId={caseId} placementId={p.id} />}
                    </li>
                  );
                })}
              </ul>
              {c.suspects.length > 0 && c.locations.length > 0 ? (
                <AddPlacementForm caseId={caseId} suspects={c.suspects} locations={c.locations} evidence={c.evidence} />
              ) : (
                <p className="text-sm text-slate-400">Add a suspect and a location first.</p>
              )}
            </section>
          </div>
        </div>
      </main>
    </AppShell>
  );
}
