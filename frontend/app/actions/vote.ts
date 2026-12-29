'use server'

import { redirect } from 'next/navigation'
import { API_INTERNAL_BASE_URL } from '@/lib/api'
import { cookieHeader, isSignedOutResponse } from '@/lib/session'
import { forwardedForHeader } from '@/lib/client-ip'

export type VoteState = {
    error: string | null
    /** True when the session is missing or expired, so the form can offer a sign-in link. */
    signInRequired?: boolean
}

const votingPeriodErrors: Record<string, string> = {
    ElectionNotStarted: 'Voting has not opened yet.',
    ElectionEnded: 'Voting has closed.',
}

/** The message for a vote refused because it is outside the voting period, or `null` for any other response. */
async function votingPeriodError(response: Response): Promise<string | null> {
    if (response.status !== 403) return null

    const problem: { codes?: string[] } | null = await response.json().catch(() => null)
    return votingPeriodErrors[problem?.codes?.[0] ?? ''] ?? null
}

export async function castVote(_prevState: VoteState, partyId: string): Promise<VoteState> {
    const failed = { error: 'Your vote could not be submitted. Please try again.' }

    // Server actions can be called directly, so the argument is untrusted. The API authorizes the voter.
    if (!/^\d+$/.test(partyId)) return failed

    let response: Response

    try {
        // The party goes in the body, never the URL: proxies and access logs record URLs.
        response = await fetch(`${API_INTERNAL_BASE_URL}/api/voting/vote`, {
            method: 'POST',
            headers: { Cookie: await cookieHeader(), 'Content-Type': 'application/json', ...(await forwardedForHeader()) },
            body: JSON.stringify({ partyId: Number(partyId) }),
            cache: 'no-store',
            redirect: 'manual',
        })
    } catch {
        return { error: 'We could not reach the server. Please try again shortly.' }
    }

    // Checked first: the API also answers 403 outside the voting period, which does not mean signed out.
    const periodError = await votingPeriodError(response)
    
    if (periodError) return { error: periodError }
    if (isSignedOutResponse(response)) return { error: 'Sign in to cast your vote.', signInRequired: true }
    if (response.status === 409) return { error: 'Our records show that you have already voted.' }
    if (!response.ok) return failed

    redirect('/thank-you')
}
