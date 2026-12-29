'use client'

import Link from 'next/link'
import { useActionState } from 'react'
import { UserPlus } from 'lucide-react'
import { register } from '@/app/actions/auth'
import { PROVINCES, RegisterFormState } from '@/lib/definitions'
import { usePasswordPair } from '@/lib/use-password-pair'
import { Panel, PanelHeader } from '@/components/panel'
import { FormAlert, PasswordField, PasswordRules, SelectField, SubmitButton, TextField } from '@/components/form-fields'

const initialState: RegisterFormState = {
  errors: {},
  values: {
    username: '',
    email: '',
    firstname: '',
    lastname: '',
    identitynumber: '',
    phonenumber: '',
    street: '',
    suburb: '',
    city: '',
    province: '',
    postalcode: '',
  },
}

export function RegisterForm() {
  const [state, action, pending] = useActionState(register, initialState)
  const passwords = usePasswordPair()
  const errors = state?.errors ?? {}
  const values = state?.values ?? initialState.values

  return (
    <Panel>
      <PanelHeader
        icon={<UserPlus className="size-6" aria-hidden />}
        title="Create your voter account"
        description="Enter your details as they appear on your South African ID."
      />

      <form action={action} onReset={passwords.onFormReset} className="flex flex-col gap-5" noValidate>
        {state?.message ? <FormAlert>{state.message}</FormAlert> : null}

        <div className="grid gap-4 md:grid-cols-2">
          <TextField name="firstname" label="First name" autoComplete="given-name" placeholder="John"
            defaultValue={values.firstname} errors={errors.firstname} required />
          <TextField name="lastname" label="Last name" autoComplete="family-name" placeholder="Doe"
            defaultValue={values.lastname} errors={errors.lastname} required />
          <TextField name="identitynumber" label="ID number" inputMode="numeric" maxLength={13} placeholder="8001015009087"
            defaultValue={values.identitynumber} errors={errors.identitynumber}
            hint="13 digits. You must be 18 or older to register." required />
          <TextField name="phonenumber" label="Phone number" type="tel" inputMode="numeric" maxLength={10}
            autoComplete="tel" placeholder="0754863125" defaultValue={values.phonenumber}
            errors={errors.phonenumber} required />
          <TextField name="username" label="Username" autoComplete="username" placeholder="johndoe"
            defaultValue={values.username} errors={errors.username} optional
            hint="Leave blank to sign in with your email address." />
          <TextField name="email" label="Email" type="email" autoComplete="email" placeholder="johndoe@example.com"
            defaultValue={values.email} errors={errors.email}
            hint="We'll send a confirmation link to this address." required />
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

        <div className="grid gap-4 md:grid-cols-2">
          <div className="flex flex-col gap-2">
            <PasswordField name="password" label="Password" autoComplete="new-password"
              errors={errors.password?.length ? [`Password must ${errors.password.join(', ')}.`] : undefined}
              onChange={passwords.onPasswordChange} required />
            <PasswordRules value={passwords.password} />
          </div>
          <PasswordField name="confirmpassword" label="Confirm password" autoComplete="new-password"
            errors={passwords.confirmationErrors(errors.confirmpassword)} onChange={passwords.onConfirmationChange} required />
        </div>

        <SubmitButton pending={pending} pendingLabel="Creating account…">Register</SubmitButton>

        <p className="text-center text-[13px] text-cei-gray">
          Already registered?{' '}
          <Link href="/login" className="font-medium text-cei-blue hover:underline">Sign in</Link>
        </p>
      </form>
    </Panel>
  )
}
