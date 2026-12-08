import { PageShell } from "@/components/page-shell"
import { ResendConfirmationForm } from "@/components/resend-confirmation-form"

export default async function Page({ searchParams }: { searchParams: Promise<{ [key: string]: string | string[] | undefined }> }) {
  const { email } = await searchParams

  return (
    <PageShell widthClass="max-w-md">
      <ResendConfirmationForm defaultEmail={typeof email === "string" ? email : ""} />
    </PageShell>
  )
}
