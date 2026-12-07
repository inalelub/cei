import Link from "next/link";
import { MailCheck } from "lucide-react";
import { PageShell } from "@/components/page-shell";
import { Panel, PanelHeader } from "@/components/panel";

export default function Page() {
  return (
    <PageShell widthClass="max-w-md">
      <Panel>
        <PanelHeader
          icon={<MailCheck className="size-6" aria-hidden />}
          title="Email confirmed"
          description="Thank you for confirming your email address."
        />
        <p className="mb-6 text-sm leading-relaxed text-cei-ink">
          Your account is ready. Sign in to view the parties and cast your vote.
        </p>
        <Link
          href="/login"
          className="inline-flex h-12 w-full items-center justify-center rounded-control bg-cei-blue px-4 text-sm font-semibold tracking-[0.03em] text-white uppercase hover:bg-cei-blue-dark"
        >
          Go to sign in
        </Link>
      </Panel>
    </PageShell>
  );
}
