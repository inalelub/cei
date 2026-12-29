'use client'

import { useActionState, useState } from 'react'
import { Lock, Pencil, UserRound } from 'lucide-react'
import { updateProfile } from '@/app/actions/auth'
import { PROVINCES, ProfileFormState } from '@/lib/definitions'
import type { CurrentUser } from '@/lib/session'
import { Panel, PanelHeader } from '@/components/panel'
import { FormAlert, SavedStatus, SecondaryButton, SelectField, SubmitButton, TextField } from '@/components/form-fields'

function maskIdentityNumber(identityNumber: string): string {
  return identityNumber.length > 4 ? `${'•'.repeat(identityNumber.length - 4)}${identityNumber.slice(-4)}` : identityNumber
}

/** The account details, with an edit mode for the ones a voter can correct. */
export function ProfileDetails({ user }: { user: CurrentUser }) {
  const [editing, setEditing] = useState(false)
  const [saved, setSaved] = useState(false)
  const { address } = user

  if (editing) {
    return (
      <EditDetailsForm
        user={user}
        onCancel={() => setEditing(false)}
        onSaved={() => {
          setEditing(false)
          setSaved(true)
        }}
      />
    )
  }

  const details = [
    { label: 'First name', value: user.firstName },
    { label: 'Last name', value: user.lastName },
    { label: 'Email', value: user.email },
    { label: 'Phone number', value: user.phoneNumber },
    { label: 'ID number', value: maskIdentityNumber(user.identityNumber) },
    {
      label: 'Address',
      value: address
        ? [address.street, address.suburb, address.city, PROVINCES[address.province], address.postalCode].join(', ')
        : 'Not on file',
    },
  ]

  return (
    <Panel>
      <PanelHeader
        icon={<UserRound className="size-6" aria-hidden />}
        title={`${user.firstName} ${user.lastName}`}
        description="Your voter account details."
      />

      <dl className="divide-y divide-cei-border border-y border-cei-border">
        {details.map(({ label, value }) => (
          <div key={label} className="flex flex-col gap-0.5 py-3 sm:flex-row sm:items-center sm:gap-6">
            <dt className="w-32 shrink-0 text-[13px] text-cei-gray">{label}</dt>
            <dd className="min-w-0 wrap-break-word text-sm font-medium text-cei-navy">{value}</dd>
          </div>
        ))}
      </dl>

      <div className="mt-6 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        {saved ? (
          <SavedStatus>Your details have been saved.</SavedStatus>
        ) : (
          <p className="text-[13px] text-cei-gray">
            {address ? 'Moved house or changed number? Keep your details up to date.' : 'Add your residential address to complete your account.'}
          </p>
        )}
        <SecondaryButton onClick={() => { setSaved(false); setEditing(true) }}>
          <Pencil className="size-4" aria-hidden /> Edit details
        </SecondaryButton>
      </div>
    </Panel>
  )
}

function EditDetailsForm({ user, onCancel, onSaved }: { user: CurrentUser; onCancel: () => void; onSaved: () => void }) {
  const initialState: ProfileFormState = {
    values: {
      firstname: user.firstName,
      lastname: user.lastName,
      phonenumber: user.phoneNumber,
      street: user.address?.street ?? '',
      suburb: user.address?.suburb ?? '',
      city: user.address?.city ?? '',
      province: user.address?.province ?? '',
      postalcode: user.address?.postalCode ?? '',
    },
  }

  const [state, action, pending] = useActionState(async (prevState: ProfileFormState, formData: FormData) => {
    const next = await updateProfile(prevState, formData)
    if (next.saved) onSaved()
    return next
  }, initialState)

  const errors = state.errors ?? {}
  const { values } = state

  return (
    <Panel>
      <PanelHeader
        icon={<Pencil className="size-6" aria-hidden />}
        title="Edit your details"
        description="Correct your name, phone number or address."
      />

      <form action={action} className="flex flex-col gap-5" noValidate>
        {state.message ? <FormAlert>{state.message}</FormAlert> : null}

        <div className="grid gap-4 md:grid-cols-2">
          <TextField name="firstname" label="First name" autoComplete="given-name"
            defaultValue={values.firstname} errors={errors.firstname} required />
          <TextField name="lastname" label="Last name" autoComplete="family-name"
            defaultValue={values.lastname} errors={errors.lastname} required />
          <TextField name="phonenumber" label="Phone number" type="tel" inputMode="numeric" maxLength={10}
            autoComplete="tel" defaultValue={values.phonenumber} errors={errors.phonenumber} required />
        </div>

        <fieldset className="grid gap-4 md:grid-cols-2">
          <legend className="mb-3 text-sm font-semibold text-cei-navy">Residential address</legend>
          <div className="md:col-span-2">
            <TextField name="street" label="Street address" autoComplete="address-line1" maxLength={128}
              placeholder="12 Church Street" defaultValue={values.street} errors={errors.street} required />
          </div>
          <TextField name="suburb" label="Suburb" autoComplete="address-level3" maxLength={128} placeholder="Arcadia"
            defaultValue={values.suburb} errors={errors.suburb} required />
          <TextField name="city" label="City or town" autoComplete="address-level2" maxLength={128} placeholder="Pretoria"
            defaultValue={values.city} errors={errors.city} required />
          {/* The key remounts the select, so the form reset after a failed submit keeps the chosen province. */}
          <SelectField key={values.province} name="province" label="Province" autoComplete="address-level1"
            defaultValue={values.province} errors={errors.province} required>
            <option value="" disabled>Select a province</option>
            {Object.entries(PROVINCES).map(([code, name]) => (
              <option key={code} value={code}>{name}</option>
            ))}
          </SelectField>
          <TextField name="postalcode" label="Postal code" autoComplete="postal-code" inputMode="numeric" maxLength={4}
            placeholder="0083" defaultValue={values.postalcode} errors={errors.postalcode} required />
        </fieldset>

        <div className="flex items-start gap-2.5 rounded-control bg-cei-stat-grey px-3.5 py-3 text-[13px] text-cei-gray">
          <Lock className="mt-0.5 size-4 shrink-0" aria-hidden />
          <p>
            Your ID number ({maskIdentityNumber(user.identityNumber)}) identifies you as a voter, and your email address
            ({user.email}) signs you in, so they can&apos;t be changed here.
          </p>
        </div>

        <div className="grid gap-3 sm:grid-cols-[auto_1fr]">
          <SecondaryButton onClick={onCancel} disabled={pending} className="h-12 sm:px-6">Cancel</SecondaryButton>
          <SubmitButton pending={pending} pendingLabel="Saving…">Save changes</SubmitButton>
        </div>
      </form>
    </Panel>
  )
}
