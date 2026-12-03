import { PageShell } from "@/components/page-shell";
import { InvalidResetLink, ResetPasswordForm } from "@/components/reset-password-form";

/** Opened from the link in the password reset email: /reset-password?email=…&token=… */
export default async function Page({
  searchParams,
}: {
  searchParams: Promise<{ [key: string]: string | string[] | undefined }>;
}) {
  const { email, token } = await searchParams;

  return (
    <PageShell widthClass="max-w-md">
      {typeof email === "string" && email && typeof token === "string" && token ? (
        <ResetPasswordForm email={email} token={token} />
      ) : (
        <InvalidResetLink />
      )}
    </PageShell>
  );
}
