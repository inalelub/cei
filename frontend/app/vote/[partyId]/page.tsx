import { Suspense } from "react";
import { PageShell } from "@/components/page-shell";
import { LoadingStatus } from "@/components/loading-status";
import { VoteConfirmation } from "@/components/vote-confirmation";
import { requireVoterWhoHasNotVoted } from "@/lib/session";
import { getParties } from "@/lib/parties";

async function SelectedParty({ partyId }: { partyId: string }) {
  const result = await getParties();
  const party = result.parties?.find((item) => String(item.id) === partyId) ?? null;

  return (
    <VoteConfirmation
      partyId={partyId}
      party={party}
      loadError={party ? null : (result.error ?? "not-found")}
    />
  );
}

export default async function VotePage({ params }: PageProps<"/vote/[partyId]">) {
  await requireVoterWhoHasNotVoted();
  const { partyId } = await params;

  return (
    <PageShell>
      <Suspense fallback={<LoadingStatus label="Loading party…" />}>
        <SelectedParty partyId={partyId} />
      </Suspense>
    </PageShell>
  );
}
