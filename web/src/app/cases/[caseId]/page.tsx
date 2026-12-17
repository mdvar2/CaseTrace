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

  if (details.isPending) return <main className="p-6">Loading case...</main>;
  if (details.isError)
    return (
      <main className="space-y-2 p-6">
        <p role="alert" className="text-red-600">{details.error.message}</p>
        <Link href="/" className="underline">Back to cases</Link>
      </main>
    );

  const c = details.data;
  const suspectName = new Map(c.suspects.map((s) => [s.id, s.name]));
  const locationName = new Map(c.locations.map((l) => [l.id, l.name]));
  const withdrawnEvidence = new Set(c.evidence.filter((e) => e.isWithdrawn).map((e) => e.id));

  return (
    <main className="mx-auto max-w-6xl space-y-6 p-6">
      <header>
        <Link href="/" className="text-sm underline">All cases</Link>
        <h1 className="text-3xl font-bold">{c.case.title}</h1>
        {c.case.summary && <p className="text-neutral-600">{c.case.summary}</p>}
        <p className="text-xs text-neutral-500">Opened {formatSast(c.case.createdAtUtc)}</p>
        <div className="mt-2"><DeleteCaseButton caseId={caseId} /></div>
        
      </header>

      <div className="grid gap-6 lg:grid-cols-2">
        <div className="lg:sticky lg:top-6 lg:self-start">
          {analysis.isPending && <p>Analysing...</p>}
          {analysis.isError && <p role="alert" className="text-red-600">{analysis.error.message}</p>}
          {analysis.data && <CaseAnalysis analysis={analysis.data} />}
        </div>

        <div className="space-y-8">
          <section className="space-y-2">
            <h2 className="text-lg font-semibold">Suspects</h2>
            <ul className="text-sm">
              {c.suspects.map((s) => (
                <li key={s.id}>
                  <strong>{s.name}</strong>
                  {s.description && <span className="text-neutral-500"> - {s.description}</span>}
                  <RenameButton caseId={caseId} kind="suspect" id={s.id} currentName={s.name} />
                </li>
              ))}
            </ul>
            <AddSuspectForm caseId={caseId} />
          </section>

          <section className="space-y-2">
            <h2 className="text-lg font-semibold">Locations</h2>
            <ul className="text-sm">
              {c.locations.map((l) => (
                <li key={l.id}>
                  {l.name}
                  <RenameButton caseId={caseId} kind="location" id={l.id} currentName={l.name} />
                </li>
              ))}
            </ul>
            <AddLocationForm caseId={caseId} />
          </section>

          <section className="space-y-2">
            <h2 className="text-lg font-semibold">Evidence and statements</h2>
            <p className="text-xs text-neutral-500">Made a mistake? Withdraw it and add the correct one. Withdrawn items stay on record, but the analysis ignores them.</p>
            <ul className="space-y-3">
              {c.evidence.map((e) => (
                <li key={e.id} className={`rounded-md border border-neutral-200 p-3 text-sm ${e.isWithdrawn ? "opacity-50" : ""}`}>
                  <div className="flex items-start justify-between gap-2">
                    <div>
                      <span className="text-xs uppercase text-neutral-500">{kindLabel[e.kind] ?? e.kind}</span>
                      <p className={e.isWithdrawn ? "line-through" : "font-medium"}>{e.label}</p>
                      {e.details && <p className="text-neutral-600">{e.details}</p>}
                    </div>
                    {e.isWithdrawn ? (
                      <span className="text-xs font-medium">Withdrawn</span>
                    ) : (
                      <WithdrawEvidenceButton caseId={caseId} evidenceId={e.id} />
                    )}
                  </div>
                  {e.links.length > 0 && (
                    <ul className="mt-1 text-xs">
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

          <section className="space-y-2">
            <h2 className="text-lg font-semibold">Timeline (placements)</h2>
            <p className="text-xs text-neutral-500">Made a mistake? Withdraw it and add the correct one. Withdrawn items stay on record, but the analysis ignores them.</p>
            <ul className="space-y-1 text-sm">
              {c.placements.map((p) => {
                const withdrawn = p.isWithdrawn || (p.evidenceId != null && withdrawnEvidence.has(p.evidenceId));
                return (
                  <li key={p.id} className={withdrawn ? "line-through opacity-50" : ""}>
                    <strong>{suspectName.get(p.suspectId)}</strong> at {locationName.get(p.locationId)},{" "}
                    {formatSast(p.startUtc)} to {formatSastTime(p.endUtc)}{" "}
                    <span className="text-neutral-500">({sourceLabel[p.source] ?? p.source})</span>
                    {!withdrawn && <WithdrawPlacementButton caseId={caseId} placementId={p.id} />}
                  </li>
                );
              })}
            </ul>
            {c.suspects.length > 0 && c.locations.length > 0 ? (
              <AddPlacementForm caseId={caseId} suspects={c.suspects} locations={c.locations} evidence={c.evidence} />
            ) : (
              <p className="text-sm text-neutral-500">Add a suspect and a location first.</p>
            )}
          </section>
        </div>
      </div>
    </main>
  );
}