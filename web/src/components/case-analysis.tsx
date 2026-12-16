import type { Schemas } from "@/lib/api";
import { formatSast, formatSastTime } from "@/lib/time";
import { sourceLabel } from "./case-forms";

function Side({ side }: { side: Schemas["ContradictionSideDto"] }) {
  return (
    <span>
      <strong>{side.locationName}</strong>, {formatSast(side.startUtc)} to {formatSastTime(side.endUtc)}
      <span className="text-neutral-500"> (according to: {sourceLabel[side.source] ?? side.source})</span>
    </span>
  );
}

export function CaseAnalysis({ analysis }: { analysis: Schemas["CaseAnalysisDto"] }) {
  return (
    <section className="space-y-6 rounded-lg border border-neutral-300 p-5">
      <div>
        <h2 className="text-lg font-semibold">Contradictions ({analysis.contradictions.length})</h2>
        {analysis.contradictions.length === 0 ? (
          <p className="text-sm text-neutral-500">No contradictions in the timeline.</p>
        ) : (
          <ul className="mt-2 space-y-2">
            {analysis.contradictions.map((c) => (
              <li key={`${c.first.placementId}-${c.second.placementId}`} className="rounded-md bg-red-50 p-3 text-sm text-red-950">
                <strong>{c.suspectName}</strong> cannot be in two places at once: <Side side={c.first} /> and{" "}
                <Side side={c.second} />
              </li>
            ))}
          </ul>
        )}
      </div>

      <div>
        <h2 className="text-lg font-semibold">Ranking</h2>
        <p className="text-sm text-neutral-500">Every point has a reason. The app ranks; you make the accusation.</p>
        <ol className="mt-2 space-y-3">
          {analysis.scores.map((s) => (
            <li key={s.suspectId} className="rounded-md border border-neutral-200 p-3">
              <div className="flex items-baseline justify-between">
                <span className="font-medium">
                  #{s.rank} {s.suspectName}
                </span>
                <span className="text-lg font-semibold">{s.total} pts</span>
              </div>
              {s.reasons.length > 0 && (
                <ul className="mt-1 space-y-1 text-sm">
                  {s.reasons.map((r, i) => (
                    <li key={i}>
                      <span className={Number(r.points) >= 0 ? "text-red-700" : "text-green-700"}>
                        {Number(r.points) > 0 ? "+" : ""}
                        {r.points}
                      </span>{" "}
                      {r.explanation}
                    </li>
                  ))}
                </ul>
              )}
            </li>
          ))}
        </ol>
      </div>
    </section>
  );
}
