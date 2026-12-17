import type { Schemas } from "@/lib/api";
import { formatSast, formatSastTime } from "@/lib/time";
import { sourceLabel } from "./case-forms";

function Side({ side }: { side: Schemas["ContradictionSideDto"] }) {
  return (
    <span>
      <strong>{side.locationName}</strong>, {formatSast(side.startUtc)} to {formatSastTime(side.endUtc)}
      <span className="text-red-300/80"> (according to: {sourceLabel[side.source] ?? side.source})</span>
    </span>
  );
}

const sectionHeading = "text-xs font-semibold uppercase tracking-widest text-slate-400";

export function CaseAnalysis({ analysis }: { analysis: Schemas["CaseAnalysisDto"] }) {
  const topScore = Math.max(0, ...analysis.scores.map((s) => Number(s.total)));
  return (
    <section className="space-y-6 rounded-xl border border-slate-700 bg-slate-900/80 p-5">
      <div>
        <h2 className={sectionHeading}>Contradictions ({analysis.contradictions.length})</h2>
        {analysis.contradictions.length === 0 ? (
          <p className="mt-2 text-sm text-slate-400">No contradictions in the timeline.</p>
        ) : (
          <ul className="mt-2 space-y-2">
            {analysis.contradictions.map((c) => (
              <li key={`${c.first.placementId}-${c.second.placementId}`} className="rounded-md border-l-4 border-red-500 bg-red-950/40 p-3 text-sm text-red-200">
                <strong className="text-red-100">{c.suspectName}</strong> cannot be in two places at once: <Side side={c.first} /> and{" "}
                <Side side={c.second} />
              </li>
            ))}
          </ul>
        )}
      </div>

      <div>
        <h2 className={sectionHeading}>Ranking</h2>
        <p className="mt-1 text-sm text-slate-400">Every point has a reason. The app ranks; you make the accusation.</p>
        <ol className="mt-2 space-y-3">
          {analysis.scores.map((s) => {
            const isTop = Number(s.rank) === 1;
            const width = topScore > 0 ? (Math.max(0, Number(s.total)) / topScore) * 100 : 0;
            return (
            <li key={s.suspectId} className={`rounded-md border bg-slate-950/60 p-3 ${isTop ? "border-cyan-500" : "border-slate-700"}`}>
              <div className="flex items-baseline justify-between">
                <span className="font-medium text-slate-50">
                  <span className="font-mono text-slate-400">#{s.rank}</span> {s.suspectName}
                </span>
                <span className="font-mono text-lg font-semibold text-slate-50">{s.total} pts</span>
              </div>
              <div className="mt-2 h-1 rounded-full bg-slate-800" aria-hidden="true">
                <div className={`h-1 rounded-full ${isTop ? "bg-cyan-400" : "bg-slate-500"}`} style={{ width: `${width}%` }} />
              </div>
              {s.reasons.length > 0 && (
                <ul className="mt-2 space-y-1 text-sm text-slate-300">
                  {s.reasons.map((r, i) => (
                    <li key={i}>
                      <span className={Number(r.points) >= 0 ? "font-mono text-red-400" : "font-mono text-green-400"}>
                        {Number(r.points) > 0 ? "+" : ""}
                        {r.points}
                      </span>{" "}
                      {r.explanation}
                    </li>
                  ))}
                </ul>
              )}
            </li>
            );
          })}
        </ol>
      </div>
    </section>
  );
}
