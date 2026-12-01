'use server'

import { redirect } from 'next/navigation'
import { API_INTERNAL_BASE_URL } from '@/lib/api'
import { cookieHeader, isSignedOutResponse } from '@/lib/session'

export type VoteState = {
    error: string | null
    /** True when the session is missing or expired, so the form can offer a sign-in link. */
    signInRequired?: boolean
}

export async function castVote(_prevState: VoteState, partyId: string): Promise<VoteState> {
    const failed = { error: 'Your vote could not be submitted. Please try again.' }

    // Server actions can be called directly, so the argument is untrusted. The API authorizes the voter.
    if (!/^\d+$/.test(partyId)) return failed

    let response: Response

    try {
        response = await fetch(`${API_INTERNAL_BASE_URL}/api/voting/vote?partyId=${partyId}`, {
            method: 'POST',
            headers: { Cookie: await cookieHeader() },
            cache: 'no-store',
            redirect: 'manual',
        })
    } catch {
        return { error: 'We could not reach the server. Please try again shortly.' }
    }

    if (isSignedOutResponse(response)) return { error: 'Sign in to cast your vote.', signInRequired: true }
    if (response.status === 409) return { error: 'Our records show that you have already voted.' }
    if (!response.ok) return failed

    redirect('/thank-you')
}
