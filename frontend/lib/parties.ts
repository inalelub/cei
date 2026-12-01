import { API_INTERNAL_BASE_URL } from '@/lib/api'
import { cookieHeader, isSignedOutResponse } from '@/lib/session'
import type { PartyDefinition } from '@/lib/definitions'

export type PartiesError = 'network' | 'unauthorized' | 'server'

export type PartiesResult =
    | { parties: PartyDefinition[];
        error: null }
    | { parties: null;
        error: PartiesError }

/** The ballot, fetched on the server as the signed-in user. */
export async function getParties(): Promise<PartiesResult> {
    let response: Response

    try {
        response = await fetch(`${API_INTERNAL_BASE_URL}/api/voting/parties`, {
            headers: { Cookie: await cookieHeader() },
            cache: 'no-store',
            redirect: 'manual',
        })
    } catch {
        return { parties: null, error: 'network' }
    }

    if (isSignedOutResponse(response)) return { parties: null, error: 'unauthorized' }
    if (!response.ok) return { parties: null, error: 'server' }

    try {
        return { parties: (await response.json()) as PartyDefinition[], error: null }
    } catch {
        return { parties: null, error: 'server' }
    }
}
