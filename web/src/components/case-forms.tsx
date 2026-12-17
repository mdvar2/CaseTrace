"use client";
"use no memo"; // React Hook Form keeps its own state; the React Compiler's memoising showed stale errors and values.

import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { api, problem, type Schemas } from "@/lib/api";
import { sastInputToIso } from "@/lib/time";
import { useRouter } from "next/navigation";

export const inputClass =
  "w-full rounded-md border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100 [color-scheme:dark] placeholder:text-slate-500 focus:border-cyan-500 focus:outline-none focus:ring-2 focus:ring-cyan-500/60";
export const buttonClass =
  "rounded-md bg-cyan-500 px-3 py-2 text-sm font-semibold text-slate-950 hover:bg-cyan-400 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-cyan-400 focus-visible:ring-offset-2 focus-visible:ring-offset-slate-900 disabled:opacity-50";

export const kindLabel: Record<string, string> = {
  Cctv: "CCTV",
  Forensic: "Forensic",
  Digital: "Digital",
  Physical: "Physical",
  WitnessStatement: "Witness statement",
  Observation: "Behavioural observation",
};

export const sourceLabel: Record<string, string> = {
  SuspectStatement: "Suspect's own account (alibi)",
  WitnessStatement: "Witness statement",
  HardEvidence: "Hard evidence",
};

/** After any change, reload the case and its analysis. */
function useRefreshCase(caseId: string) {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: ["case", caseId] }),
      queryClient.invalidateQueries({ queryKey: ["analysis", caseId] }),
    ]);
}

function FieldError({ message }: { message?: string }) {
  return message ? <p className="text-xs text-red-400">{message}</p> : null;
}

function ServerError({ error }: { error: Error | null }) {
  return error ? (
    <p role="alert" className="text-sm text-red-400">
      {error.message}
    </p>
  ) : null;
}

// ===== Suspect =====

const suspectSchema = z.object({
  name: z.string().trim().min(1, "Name is required.").max(200),
  description: z.string().max(2000),
});

export function AddSuspectForm({ caseId }: { caseId: string }) {
  const refresh = useRefreshCase(caseId);
  const form = useForm({ resolver: zodResolver(suspectSchema), defaultValues: { name: "", description: "" } });
  const save = useMutation({
    mutationFn: async (v: z.output<typeof suspectSchema>) => {
      const { error } = await api.POST("/api/v1/cases/{caseId}/suspects", {
        params: { path: { caseId } },
        body: { name: v.name, description: v.description || null },
      });
      if (error) throw problem(error);
    },
    onSuccess: async () => {
      form.reset();
      await refresh();
    },
  });

  return (
    <form onSubmit={form.handleSubmit((v) => save.mutate(v))} className="space-y-2">
      <input {...form.register("name")} placeholder="Name (fictional)" aria-label="Suspect name" className={inputClass} />
      <FieldError message={form.formState.errors.name?.message} />
      <input {...form.register("description")} placeholder="Description (optional)" aria-label="Suspect description" className={inputClass} />
      <button type="submit" disabled={save.isPending} className={buttonClass}>
        Add suspect
      </button>
      <ServerError error={save.error} />
    </form>
  );
}

// ===== Location =====

const locationSchema = z.object({ name: z.string().trim().min(1, "Name is required.").max(200) });

export function AddLocationForm({ caseId }: { caseId: string }) {
  const refresh = useRefreshCase(caseId);
  const form = useForm({ resolver: zodResolver(locationSchema), defaultValues: { name: "" } });
  const save = useMutation({
    mutationFn: async (v: z.output<typeof locationSchema>) => {
      const { error } = await api.POST("/api/v1/cases/{caseId}/locations", {
        params: { path: { caseId } },
        body: { name: v.name },
      });
      if (error) throw problem(error);
    },
    onSuccess: async () => {
      form.reset();
      await refresh();
    },
  });

  return (
    <form onSubmit={form.handleSubmit((v) => save.mutate(v))} className="space-y-2">
      <input {...form.register("name")} placeholder="Location name" aria-label="Location name" className={inputClass} />
      <FieldError message={form.formState.errors.name?.message} />
      <button type="submit" disabled={save.isPending} className={buttonClass}>
        Add location
      </button>
      <ServerError error={save.error} />
    </form>
  );
}

// ===== Evidence (including witness statements and observations) =====

const evidenceKinds = ["Cctv", "Forensic", "Digital", "Physical", "WitnessStatement", "Observation"] as const;

const evidenceSchema = z.object({
  kind: z.enum(evidenceKinds),
  label: z.string().trim().min(1, "Label is required.").max(200),
  details: z.string().max(4000),
});

export function AddEvidenceForm({ caseId }: { caseId: string }) {
  const refresh = useRefreshCase(caseId);
  const form = useForm({
    resolver: zodResolver(evidenceSchema),
    defaultValues: { kind: "Cctv" as const, label: "", details: "" },
  });
  const save = useMutation({
    mutationFn: async (v: z.output<typeof evidenceSchema>) => {
      const { error } = await api.POST("/api/v1/cases/{caseId}/evidence", {
        params: { path: { caseId } },
        body: { kind: v.kind, label: v.label, details: v.details || null },
      });
      if (error) throw problem(error);
    },
    onSuccess: async () => {
      form.reset();
      await refresh();
    },
  });

  return (
    <form onSubmit={form.handleSubmit((v) => save.mutate(v))} className="space-y-2">
      <select {...form.register("kind")} aria-label="Evidence kind" className={inputClass}>
        {evidenceKinds.map((k) => (
          <option key={k} value={k}>
            {kindLabel[k]}
          </option>
        ))}
      </select>
      <input {...form.register("label")} placeholder="Label, e.g. CCTV at the garage at 21:15" aria-label="Evidence label" className={inputClass} />
      <FieldError message={form.formState.errors.label?.message} />
      <textarea {...form.register("details")} placeholder="Details or statement text (optional)" aria-label="Evidence details" className={inputClass} rows={2} />
      <button type="submit" disabled={save.isPending} className={buttonClass}>
        Add evidence
      </button>
      <ServerError error={save.error} />
    </form>
  );
}

const linkSchema = z.object({
  suspectId: z.string().min(1, "Choose a suspect."),
  type: z.enum(["Implicates", "Exonerates"]),
});

export function LinkEvidenceForm({
  caseId,
  evidenceId,
  suspects,
}: {
  caseId: string;
  evidenceId: string;
  suspects: Schemas["SuspectDto"][];
}) {
  const refresh = useRefreshCase(caseId);
  const form = useForm({
    resolver: zodResolver(linkSchema),
    defaultValues: { suspectId: "", type: "Implicates" as const },
  });
  const save = useMutation({
    mutationFn: async (v: z.output<typeof linkSchema>) => {
      const { error } = await api.POST("/api/v1/cases/{caseId}/evidence/{evidenceId}/links", {
        params: { path: { caseId, evidenceId } },
        body: { suspectId: v.suspectId, type: v.type },
      });
      if (error) throw problem(error);
    },
    onSuccess: async () => {
      form.reset();
      await refresh();
    },
  });

  return (
    <form onSubmit={form.handleSubmit((v) => save.mutate(v))} className="flex flex-wrap items-start gap-2">
      <select {...form.register("suspectId")} aria-label="Suspect to link" className={`${inputClass} w-auto`}>
        <option value="">Link to suspect...</option>
        {suspects.map((s) => (
          <option key={s.id} value={s.id}>
            {s.name}
          </option>
        ))}
      </select>
      <select {...form.register("type")} aria-label="Link type" className={`${inputClass} w-auto`}>
        <option value="Implicates">Implicates</option>
        <option value="Exonerates">Exonerates</option>
      </select>
      <button type="submit" disabled={save.isPending} className={buttonClass}>
        Link
      </button>
      <FieldError message={form.formState.errors.suspectId?.message} />
      <ServerError error={save.error} />
    </form>
  );
}

export function WithdrawEvidenceButton({ caseId, evidenceId }: { caseId: string; evidenceId: string }) {
  const refresh = useRefreshCase(caseId);
  const withdraw = useMutation({
    mutationFn: async () => {
      const { error } = await api.POST("/api/v1/cases/{caseId}/evidence/{evidenceId}/withdraw", {
        params: { path: { caseId, evidenceId } },
      });
      if (error) throw problem(error);
    },
    onSuccess: refresh,
  });

  return (
    <button
      type="button"
      onClick={() => withdraw.mutate()}
      disabled={withdraw.isPending}
      className="rounded-md border border-slate-600 px-3 py-1 text-xs text-slate-200 hover:border-cyan-500 hover:text-cyan-300 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-cyan-400"
    >
      Withdraw
    </button>
  );
}

// ===== Placement: who was where, when =====

const sources = ["SuspectStatement", "WitnessStatement", "HardEvidence"] as const;

const placementSchema = z
  .object({
    suspectId: z.string().min(1, "Choose a suspect."),
    locationId: z.string().min(1, "Choose a location."),
    start: z.string().min(1, "Start is required."),
    end: z.string().min(1, "End is required."),
    source: z.enum(sources),
    evidenceId: z.string(),
    note: z.string().max(1000),
  })
  // Same rule as the API and the database (decision 0001). The API stays the authority.
  .refine((v) => !v.start || !v.end || v.end > v.start, {
    message: "End must be after start.",
    path: ["end"],
  });

export function AddPlacementForm({
  caseId,
  suspects,
  locations,
  evidence,
}: {
  caseId: string;
  suspects: Schemas["SuspectDto"][];
  locations: Schemas["LocationDto"][];
  evidence: Schemas["EvidenceDto"][];
}) {
  const refresh = useRefreshCase(caseId);
  const form = useForm({
    resolver: zodResolver(placementSchema),
    defaultValues: {
      suspectId: "",
      locationId: "",
      start: "",
      end: "",
      source: "SuspectStatement" as const,
      evidenceId: "",
      note: "",
    },
  });
  const save = useMutation({
    mutationFn: async (v: z.output<typeof placementSchema>) => {
      const { error } = await api.POST("/api/v1/cases/{caseId}/placements", {
        params: { path: { caseId } },
        body: {
          suspectId: v.suspectId,
          locationId: v.locationId,
          start: sastInputToIso(v.start),
          end: sastInputToIso(v.end),
          source: v.source,
          evidenceId: v.evidenceId || null,
          note: v.note || null,
        },
      });
      if (error) throw problem(error);
    },
    onSuccess: async () => {
      form.reset();
      await refresh();
    },
  });
  const errors = form.formState.errors;

  return (
    <form onSubmit={form.handleSubmit((v) => save.mutate(v))} className="space-y-2">
      <select {...form.register("suspectId")} aria-label="Suspect" className={inputClass}>
        <option value="">Suspect...</option>
        {suspects.map((s) => (
          <option key={s.id} value={s.id}>
            {s.name}
          </option>
        ))}
      </select>
      <FieldError message={errors.suspectId?.message} />
      <select {...form.register("locationId")} aria-label="Location" className={inputClass}>
        <option value="">Location...</option>
        {locations.map((l) => (
          <option key={l.id} value={l.id}>
            {l.name}
          </option>
        ))}
      </select>
      <FieldError message={errors.locationId?.message} />
      <p className="text-xs text-slate-400">Times are South African time (SAST).</p>
      <div className="grid grid-cols-2 gap-2">
        <label className="text-sm text-slate-300">
          From
          <input type="datetime-local" {...form.register("start")} className={inputClass} />
        </label>
        <label className="text-sm text-slate-300">
          To
          <input type="datetime-local" {...form.register("end")} className={inputClass} />
        </label>
      </div>
      <FieldError message={errors.start?.message ?? errors.end?.message} />
      <select {...form.register("source")} aria-label="According to" className={inputClass}>
        {sources.map((s) => (
          <option key={s} value={s}>
            According to: {sourceLabel[s]}
          </option>
        ))}
      </select>
      <select {...form.register("evidenceId")} aria-label="Comes from evidence" className={inputClass}>
        <option value="">Not from a piece of evidence</option>
        {evidence.filter((e) => !e.isWithdrawn).map((e) => (
          <option key={e.id} value={e.id}>
            From: {e.label}
          </option>
        ))}
      </select>
      <input {...form.register("note")} placeholder="Note (optional)" aria-label="Placement note" className={inputClass} />
      <button type="submit" disabled={save.isPending} className={buttonClass}>
        Add placement
      </button>
      <ServerError error={save.error} />
    </form>
  );
}


// ===== Corrections =====

export function WithdrawPlacementButton({ caseId, placementId }: { caseId: string; placementId: string }) {
  const refresh = useRefreshCase(caseId);
  const withdraw = useMutation({
    mutationFn: async () => {
      const { error } = await api.POST("/api/v1/cases/{caseId}/placements/{placementId}/withdraw", {
        params: { path: { caseId, placementId } },
      });
      if (error) throw problem(error);
    },
    onSuccess: refresh,
  });

  return (
    <button
      type="button"
      onClick={() => withdraw.mutate()}
      disabled={withdraw.isPending}
      className="ml-2 rounded-md border border-slate-600 px-2 py-0.5 text-xs text-slate-200 hover:border-cyan-500 hover:text-cyan-300 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-cyan-400"
    >
      Withdraw
    </button>
  );
}

/** Locations and suspects are names on a list, not claims, so they may be renamed. */
export function RenameButton({
  caseId,
  kind,
  id,
  currentName,
}: {
  caseId: string;
  kind: "location" | "suspect";
  id: string;
  currentName: string;
}) {
  const refresh = useRefreshCase(caseId);
  const rename = useMutation({
    mutationFn: async (name: string) => {
      const { error } =
        kind === "location"
          ? await api.PUT("/api/v1/cases/{caseId}/locations/{locationId}", {
              params: { path: { caseId, locationId: id } },
              body: { name },
            })
          : await api.PUT("/api/v1/cases/{caseId}/suspects/{suspectId}", {
              params: { path: { caseId, suspectId: id } },
              body: { name },
            });
      if (error) throw problem(error);
    },
    onSuccess: refresh,
  });

  return (
    <>
      <button
        type="button"
        onClick={() => {
          const name = window.prompt(`Rename ${kind}`, currentName)?.trim();
          if (name && name !== currentName) rename.mutate(name);
        }}
        disabled={rename.isPending}
        className="ml-2 rounded-md border border-slate-600 px-2 py-0.5 text-xs text-slate-200 hover:border-cyan-500 hover:text-cyan-300 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-cyan-400"
      >
        Rename
      </button>
      {rename.error && <span role="alert" className="ml-2 text-xs text-red-400">{rename.error.message}</span>}
    </>
  );
}

export function DeleteCaseButton({ caseId }: { caseId: string }) {
  const router = useRouter();
  const queryClient = useQueryClient();
  const remove = useMutation({
    mutationFn: async () => {
      const { error } = await api.DELETE("/api/v1/cases/{caseId}", { params: { path: { caseId } } });
      if (error) throw problem(error);
    },
    onSuccess: async () => {
      router.push("/");
      await queryClient.invalidateQueries({ queryKey: ["cases"] });
    },
  });

  return (
    <button
      type="button"
      disabled={remove.isPending}
      onClick={() => {
        if (window.confirm("Delete this case and everything in it? This cannot be undone.")) remove.mutate();
      }}
      className="rounded-md border border-red-500 px-3 py-1 text-xs text-red-400 hover:bg-red-950/40 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-cyan-400"
    >
      Delete case
    </button>
  );
}