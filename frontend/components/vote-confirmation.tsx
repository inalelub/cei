"use client";

import Link from "next/link";
import { startTransition, useActionState } from "react";
import { ArrowLeft, CheckCircle2, Lock, TriangleAlert } from "lucide-react";
import { Panel, PanelHeader } from "@/components/panel";
import { castVote, type VoteState } from "@/app/actions/vote";
import type { PartyDefinition } from "@/lib/definitions";
import type { PartiesError } from "@/lib/parties";

type LoadError = PartiesError | "not-found";

const loadErrorCopy: Record<LoadError, string> = {
  network: "We could not reach the server. Please try again shortly.",
  unauthorized: "Sign in to cast your vote.",
  server: "The selected party could not be loaded.",
  "not-found": "The selected party could not be found.",
};

const initialState: VoteState = { error: null };

type VoteConfirmationProps = {
  partyId: string;
  party: PartyDefinition | null;
  loadError: LoadError | null;
};

/** Shows the chosen party and casts the vote through a server action. */
export function VoteConfirmation({ partyId, party, loadError }: VoteConfirmationProps) {
  // `isSubmitting` stays true through the redirect, so the button can't be pressed again.
  const [state, submitVote, isSubmitting] = useActionState(castVote, initialState);
  const error = loadError ? loadErrorCopy[loadError] : state.error;
  const signInRequired = loadError === "unauthorized" || state.signInRequired;

  const name = party ? (party.partyName ?? party.name ?? `Party ${party.id}`) : "";

  return (
    <Panel>
      <PanelHeader
        icon={<CheckCircle2 className="size-6" aria-hidden />}
        title="Confirm your vote"
        description="Review your choice before it is cast."
      />

      {party ? (
        <>
          <div className="flex items-center gap-4 rounded-card border border-cei-border bg-cei-stat-grey px-4 py-4">
            {party.logoUrl ? (
              // eslint-disable-next-line @next/next/no-img-element -- logos are arbitrary external URLs
              <img src={party.logoUrl} alt="" className="size-13 shrink-0 rounded-full border border-cei-border bg-white object-contain p-1" />
            ) : (
              <span aria-hidden className="flex size-13 shrink-0 items-center justify-center rounded-full bg-cei-blue-tint text-[15px] font-bold tracking-[0.02em] text-cei-header">
                {String(party.partyAbbreviation ?? name.slice(0, 3)).toUpperCase().slice(0, 4)}
              </span>
            )}
            <div className="min-w-0">
              <p className="text-[17px] leading-6 font-medium text-cei-navy">{name}</p>
              {party.partyAbbreviation && (
                <p className="text-[13px] leading-[1.45] text-cei-gray">{party.partyAbbreviation}</p>
              )}
            </div>
          </div>

          <p className="mt-5 text-[13px] leading-[1.45] text-cei-gray">
            Your vote can only be submitted once and cannot be changed afterwards.
          </p>

          {error && (
            <p role="alert" className="mt-4 rounded-control bg-cei-error-tint px-3.5 py-3 text-sm font-medium text-cei-error">
              {error}{" "}
              {signInRequired && (
                <Link href="/login" className="font-semibold underline">Sign in</Link>
              )}
            </p>
          )}

          <div className="mt-6 flex flex-col-reverse gap-3 sm:flex-row sm:justify-end">
            <Link
              href="/parties"
              className="inline-flex h-10 items-center justify-center gap-2 rounded-control border border-cei-border bg-white px-5 text-sm font-semibold tracking-[0.03em] text-cei-navy uppercase hover:bg-cei-stat-grey focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-cei-blue"
            >
              <ArrowLeft className="size-4" aria-hidden /> Back to parties
            </Link>
            <button
              type="button"
              onClick={() => startTransition(() => submitVote(partyId))}
              disabled={isSubmitting}
              className="inline-flex h-10 items-center justify-center rounded-control bg-cei-blue px-5 text-sm font-semibold tracking-[0.03em] text-white uppercase shadow-[0_2px_2px_#00000024,0_1px_5px_#0000001f] hover:bg-cei-blue-dark focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-cei-blue disabled:cursor-not-allowed disabled:opacity-60"
            >
              {isSubmitting ? "Submitting…" : "Cast vote"}
            </button>
          </div>

          <p className="mt-6 flex items-center justify-center gap-2 text-center text-[13px] text-cei-gray">
            <Lock className="size-4 shrink-0 text-cei-success" aria-hidden />
            Your vote is secret. Nobody, including the CEI, can see who you voted for.
          </p>
        </>
      ) : (
        <div role="alert" className="flex flex-col items-center gap-3 px-2 py-6 text-center">
          <span className="flex size-12 items-center justify-center rounded-full bg-cei-error-tint text-cei-error">
            <TriangleAlert className="size-6" aria-hidden />
          </span>
          <p className="max-w-md text-sm text-cei-gray">{error}</p>
          <div className="flex gap-4 text-sm font-semibold">
            {signInRequired && (
              <Link href="/login" className="text-cei-blue hover:underline">Sign in</Link>
            )}
            <Link href="/parties" className="text-cei-blue hover:underline">Return to parties</Link>
          </div>
        </div>
      )}
    </Panel>
  );
}
