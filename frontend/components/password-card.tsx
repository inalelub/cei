'use client'

import { useActionState, useState } from 'react'
import { KeyRound } from 'lucide-react'
import { changePassword } from '@/app/actions/auth'
import { ChangePasswordFormState } from '@/lib/definitions'
import { usePasswordPair } from '@/lib/use-password-pair'
import { Panel, PanelHeader } from '@/components/panel'
import { FormAlert, PasswordField, PasswordRules, SavedStatus, SecondaryButton, SubmitButton } from '@/components/form-fields'

/** The password card on the profile page. The form opens on request, so the page stays a summary. */
export function PasswordCard() {
  const [open, setOpen] = useState(false)
  const [changed, setChanged] = useState(false)

  return (
    <Panel>
      <PanelHeader
        icon={<KeyRound className="size-6" aria-hidden />}
        title="Password"
        description="Change the password you use to sign in."
      />

      {open ? (
        <ChangePasswordForm
          onCancel={() => setOpen(false)}
          onChanged={() => {
            setOpen(false)
            setChanged(true)
          }}
        />
      ) : (
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          {changed ? <SavedStatus>Your password has been changed.</SavedStatus> : null}
          <SecondaryButton className="self-start sm:self-auto" onClick={() => { setChanged(false); setOpen(true) }}>
            Change password
          </SecondaryButton>
        </div>
      )}
    </Panel>
  )
}

function ChangePasswordForm({ onCancel, onChanged }: { onCancel: () => void; onChanged: () => void }) {
  const passwords = usePasswordPair()
  // Runs in the browser: calls the server action, then closes the form when the password was changed.
  const [state, action, pending] = useActionState(async (prevState: ChangePasswordFormState, formData: FormData) => {
    const next = await changePassword(prevState, formData)
    if (next.done) onChanged()
    return next
  }, {})
  const errors = state.errors ?? {}

  return (
    <form action={action} onReset={passwords.onFormReset} className="flex flex-col gap-4" noValidate>
      {state.message ? <FormAlert>{state.message}</FormAlert> : null}

      <PasswordField name="currentpassword" label="Current password" autoComplete="current-password"
        errors={errors.currentpassword} required />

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

      <PasswordField name="confirmpassword" label="Confirm new password" autoComplete="new-password"
        errors={passwords.confirmationErrors(errors.confirmpassword)} onChange={passwords.onConfirmationChange} required />

      <div className="grid gap-3 sm:grid-cols-[auto_1fr]">
        <SecondaryButton onClick={onCancel} disabled={pending} className="h-12 sm:px-6">Cancel</SecondaryButton>
        <SubmitButton pending={pending} pendingLabel="Changing password…">Change password</SubmitButton>
      </div>
    </form>
  )
}
