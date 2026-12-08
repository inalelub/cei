import Link from "next/link";
import { MailWarning } from "lucide-react";
import { PageShell } from "@/components/page-shell";
import { Panel, PanelHeader } from "@/components/panel";

const primaryButtonClass =
  "inline-flex h-12 w-full items-center justify-center rounded-control bg-cei-blue px-4 text-sm font-semibold tracking-[0.03em] text-white uppercase hover:bg-cei-blue-dark";

export default async function Page({ searchParams, } : { searchParams: Promise<{ [key: string]: string | string[] | undefined }>; })
{
  const { reason, email } = await searchParams;
  const unavailable = reason === "unavailable";
  const resendHref = typeof email === "string" && email ? `/resend-confirmation?${new URLSearchParams({ email })}` : "/resend-confirmation";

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
            : "Confirmation links stop working after 15 minutes. We can send you a new one. If you already confirmed your email, you can sign in now."}
        </p>
        {unavailable ? (
          <Link href="/login" className={primaryButtonClass}>
            Go to sign in
          </Link>
        ) : (
          <div className="flex flex-col gap-4">
            <Link href={resendHref} className={primaryButtonClass}>
              Send me a new confirmation link
            </Link>
            <p className="text-center text-[13px] text-cei-gray">
              Already confirmed?{" "}
              <Link href="/login" className="font-medium text-cei-blue hover:underline">Sign in</Link>
            </p>
          </div>
        )}
      </Panel>
    </PageShell>
  );
}
