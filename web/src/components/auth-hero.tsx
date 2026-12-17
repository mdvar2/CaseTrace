// Static decoration for the sign-in and register pages. Fictional sample data only; it never calls the API.

type Node = { id: string; x: number; y: number; label: string; kind: "suspect" | "location" | "evidence" };

const nodes: Node[] = [
  { id: "thabo", x: 50, y: 50, label: "Suspect A", kind: "suspect" },
  { id: "lerato", x: 50, y: 135, label: "Suspect B", kind: "suspect" },
  { id: "tavern", x: 165, y: 30, label: "Bar", kind: "location" },
  { id: "garage", x: 165, y: 150, label: "Depot", kind: "location" },
  { id: "phone", x: 165, y: 90, label: "Phone log", kind: "evidence" },
  { id: "witness", x: 275, y: 40, label: "Witness", kind: "evidence" },
  { id: "cctv", x: 275, y: 140, label: "CCTV", kind: "evidence" },
];

const edges: [string, string][] = [
  ["thabo", "tavern"],
  ["thabo", "phone"],
  ["lerato", "phone"],
  ["lerato", "garage"],
  ["tavern", "witness"],
  ["garage", "cctv"],
];

const nodeClass: Record<Node["kind"], string> = {
  suspect: "fill-cyan-400",
  location: "fill-slate-950 stroke-slate-400",
  evidence: "fill-amber-400",
};

const at = (id: string) => nodes.find((n) => n.id === id)!;

function LinkGraph() {
  const thabo = at("thabo");
  const garage = at("garage");
  return (
    <svg viewBox="0 0 320 180" aria-hidden="true" className="w-full max-w-md">
      {edges.map(([a, b]) => (
        <line key={a + b} x1={at(a).x} y1={at(a).y} x2={at(b).x} y2={at(b).y} className="stroke-cyan-500/40" strokeWidth={1} />
      ))}
      <line x1={thabo.x} y1={thabo.y} x2={garage.x} y2={garage.y} className="stroke-red-500" strokeWidth={1.5} strokeDasharray="4 3" />
      {nodes.map((n) => (
        <g key={n.id}>
          <circle
            cx={n.x}
            cy={n.y}
            r={n.kind === "suspect" ? 6 : 5}
            strokeWidth={1.5}
            className={`${nodeClass[n.kind]} ${n.id === "thabo" ? "animate-pulse" : ""}`}
          />
          <text x={n.x} y={n.y + 18} textAnchor="middle" className="fill-slate-400 font-mono text-[10px]">
            {n.label}
          </text>
        </g>
      ))}
    </svg>
  );
}

function TimelineTeaser() {
  return (
    <div aria-hidden="true" className="w-full max-w-md rounded-lg border border-slate-800 bg-slate-900/60 p-4 font-mono text-xs">
      <p className="mb-3 text-slate-400">Case 0417 · Saturday 20:00-22:00</p>
      <div className="flex gap-3">
        <span className="w-12 shrink-0 pt-0.5 text-slate-200">Suspect A</span>
        <div className="relative h-12 flex-1">
          <div className="absolute inset-x-0 top-0 flex h-5 items-center rounded bg-amber-400/90 px-2 text-[10px] font-semibold text-amber-950">
            Bar (his alibi)
          </div>
          {/* CCTV puts him at the garage 21:05-21:25: 54% to 71% of the two-hour window. */}
          <span className="absolute right-[48%] top-7 text-[10px] text-cyan-300">Depot (CCTV)</span>
          <div className="absolute left-[54%] top-7 h-5 w-[17%] rounded bg-cyan-400" />
          <div className="absolute -top-[3px] left-[calc(54%-3px)] h-[calc(3rem+6px)] w-[calc(17%+6px)] rounded border border-red-500" />
        </div>
      </div>
      <div className="ml-15 mt-1 flex justify-between text-[10px] text-slate-500">
        <span>20:00</span>
        <span>21:00</span>
        <span>22:00</span>
      </div>
      <p className="mt-3 text-red-400">In two places at once, 21:15</p>
    </div>
  );
}

export function AuthHero() {
  return (
    <div className="space-y-6">
      <span className="inline-block -rotate-6 rounded-sm border-2 border-red-500 px-2 py-0.5 font-mono text-xs font-bold uppercase tracking-widest text-red-400">
        Confidential · Fictional
      </span>
      <div>
        <p className="font-mono text-4xl font-bold tracking-tight text-slate-50">
          Case<span className="text-cyan-400">Trace</span>
        </p>
        <p className="mt-2 text-slate-400">Find where the stories don&apos;t match.</p>
      </div>
      <div className="hidden space-y-6 md:block">
        <LinkGraph />
        <TimelineTeaser />
      </div>
    </div>
  );
}
