import { Suspense } from "react";
import { BallotPanel, PartyList } from "@/components/party-list";
import { requireVoterWhoHasNotVoted } from "@/lib/session";
import { getParties } from "@/lib/parties";
import { PageShell } from "@/components/page-shell";
import { LoadingStatus } from "@/components/loading-status";

async function Ballot() {
  return <PartyList result={await getParties()} />;
}

/** Ballot: lists the parties a signed-in voter can choose from, then confirms the choice on the same page. */
export default async function PartiesPage() {
  await requireVoterWhoHasNotVoted();

  return (
    <PageShell widthClass="max-w-3xl">
      <Suspense fallback={<BallotPanel><LoadingStatus label="Loading parties…" /></BallotPanel>}>
        <Ballot />
      </Suspense>
    </PageShell>
  );
}
