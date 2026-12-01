import { Suspense } from "react";
import { Vote } from "lucide-react";
import { PartyList } from "@/components/party-list";
import { requireVoterWhoHasNotVoted } from "@/lib/session";
import { getParties } from "@/lib/parties";
import { PageShell } from "@/components/page-shell";
import { Panel, PanelHeader } from "@/components/panel";
import { LoadingStatus } from "@/components/loading-status";

async function Ballot() {
  return <PartyList result={await getParties()} />;
}

/** Ballot: lists the parties a signed-in voter can choose from. */
export default async function PartiesPage() {
  await requireVoterWhoHasNotVoted();

  return (
    <PageShell widthClass="max-w-3xl">
      <Panel>
        <PanelHeader
          icon={<Vote className="size-6" aria-hidden />}
          title="Choose your party"
          description="Select the party you want to represent you. You will review your choice before your vote is cast."
        />
        <Suspense fallback={<LoadingStatus label="Loading parties…" />}>
          <Ballot />
        </Suspense>
      </Panel>
    </PageShell>
  );
}
