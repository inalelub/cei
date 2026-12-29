'use client'

import Link from 'next/link'
import { useActionState } from 'react'
import { CircleCheck, KeyRound, MailWarning } from 'lucide-react'
import { resetPassword } from '@/app/actions/auth'
import { ResetPasswordFormState } from '@/lib/definitions'
import { usePasswordPair } from '@/lib/use-password-pair'
import { Panel, PanelHeader } from '@/components/panel'
import { FormAlert, PasswordField, PasswordRules, SubmitButton } from '@/components/form-fields'

const initialState: ResetPasswordFormState = {}

const linkButtonClass = 'inline-flex h-12 w-full items-center justify-center rounded-control bg-cei-blue px-4 text-sm font-semibold tracking-[0.03em] text-white uppercase shadow-[0_3px_1px_-2px_#00000033,0_2px_2px_#00000024,0_1px_5px_#0000001f] transition-colors hover:bg-cei-blue-dark focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-cei-blue'

/** Shown when the link is missing its details, expired, or was already used. */
export function InvalidResetLink() {
  return (
    <Panel>
      <PanelHeader
        icon={<MailWarning className="size-6" aria-hidden />}
        title="This link doesn't work"
        description="It is invalid, has expired or was already used."
      />
      <p className="mb-6 text-sm leading-relaxed text-cei-ink">
        Password reset links stop working after 15 minutes. Request a new link and use it straight away.
      </p>
      <Link href="/forgot-password" className={linkButtonClass}>
        Request a new link
      </Link>
    </Panel>
  )
}

export function ResetPasswordForm({ email, token }: { email: string; token: string }) {
  const [state, action, pending] = useActionState(resetPassword.bind(null, email, token), initialState)
  const passwords = usePasswordPair()
  const errors = state.errors ?? {}

  if (state.invalidLink) return <InvalidResetLink />

  if (state.done) {
    return (
      <Panel>
        <PanelHeader
          icon={<CircleCheck className="size-6" aria-hidden />}
          title="Password changed"
          description="You can now sign in with your new password."
        />
        <Link href="/login" className={linkButtonClass}>
          Go to sign in
        </Link>
      </Panel>
    )
  }

  return (
    <Panel>
      <PanelHeader
        icon={<KeyRound className="size-6" aria-hidden />}
        title="Choose a new password"
        description={`For ${email}`}
      />

      <form action={action} onReset={passwords.onFormReset} className="flex flex-col gap-4" noValidate>
        {state.message ? <FormAlert>{state.message}</FormAlert> : null}

        <div className="flex flex-col gap-2">
          <PasswordField
            name="password"
            label="New password"
            autoComplete="new-password"
            errors={errors.password?.length ? [`Password must ${errors.password.join(', ')}.`] : undefined}
            onChange={passwords.onPasswordChange}
            required
          />
          <PasswordRules value={passwords.password} />
        </div>

        <PasswordField
          name="confirmpassword"
          label="Confirm new password"
          autoComplete="new-password"
          errors={passwords.confirmationErrors(errors.confirmpassword)}
          onChange={passwords.onConfirmationChange}
          required
        />

        <SubmitButton pending={pending} pendingLabel="Saving…">Change password</SubmitButton>

        <p className="text-center text-[13px] text-cei-gray">
          Remembered it?{' '}
          <Link href="/login" className="font-medium text-cei-blue hover:underline">Back to sign in</Link>
        </p>
      </form>
    </Panel>
  )
}
