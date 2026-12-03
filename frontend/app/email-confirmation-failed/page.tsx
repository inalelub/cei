import Link from "next/link";
import { MailWarning } from "lucide-react";
import { PageShell } from "@/components/page-shell";
import { Panel, PanelHeader } from "@/components/panel";

export default async function Page({ searchParams, } : { searchParams: Promise<{ [key: string]: string | string[] | undefined }>; })
{
  const unavailable = (await searchParams).reason === "unavailable";

  return (
    <PageShell widthClass="max-w-md">
      <Panel>
        <PanelHeader
          icon={<MailWarning className="size-6" aria-hidden />}
          title="We couldn't confirm your email"
          description={unavailable ? "Something went wrong on our side." : "This link is invalid or has expired."}
        />
        <p className="mb-6 text-sm leading-relaxed text-cei-ink">
          {unavailable
            ? "We could not reach the server. Please open the link in your email again in a few minutes."
            : "Confirmation links stop working after 15 minutes. If you already confirmed your email, you can sign in now."}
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
