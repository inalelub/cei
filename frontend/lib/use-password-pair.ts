'use client'

import { useState } from 'react'

const MISMATCH = 'Passwords do not match.'

/**
 * Tracks a new password and its confirmation as the user types, so "Passwords do not match." follows the fields
 * instead of the last submit. The server action still checks the pair; its error shows only until the user edits again.
 */
export function usePasswordPair() {
  const [password, setPassword] = useState('')
  const [confirmation, setConfirmation] = useState('')

  return {
    /** The new password as typed, for the rules checklist. */
    password,
    onPasswordChange: (event: React.ChangeEvent<HTMLInputElement>) => setPassword(event.target.value),
    onConfirmationChange: (event: React.ChangeEvent<HTMLInputElement>) => setConfirmation(event.target.value),
    /** For the form's `onReset`: React empties the form after each submit, so the values are cleared with it. */
    onFormReset: () => {
      setPassword('')
      setConfirmation('')
    },
    /** The errors to show under the confirmation field, given the ones the server action returned. */
    confirmationErrors(serverErrors?: string[]): string[] | undefined {
      if (confirmation !== '' && confirmation !== password) return [MISMATCH]
      if (password !== '' || confirmation !== '') return undefined
      return serverErrors
    },
  }
}
