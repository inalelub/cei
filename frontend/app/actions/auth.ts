'use server'

import {
    RegisterFormState,
    RegisterFormErrors,
    RegisterFormScheme,
    LoginFormState,
    ForgotPasswordFormState,
    ResendConfirmationFormState,
    ResetPasswordFormState,
    ResetPasswordFormScheme,
    ProfileFormState,
    ProfileFormValues,
    ProfileFormScheme,
    ChangePasswordFormState,
    ChangePasswordFormScheme,
} from "@/lib/definitions";
import * as z from 'zod'
import { redirect } from "next/navigation";
import { refresh } from "next/cache";
import { cookies } from "next/headers";
import { API_INTERNAL_BASE_URL } from "@/lib/api";
import { cookieHeader, IDENTITY_COOKIE_PREFIX, isSignedOutResponse } from "@/lib/session";
import { forwardedForHeader } from "@/lib/client-ip";

type IdentityError = { 
    code?: string; 
    description?: string 
}

type ProblemDetails = {
    title?: string
    detail?: string
    message?: string
    errors?: Record<string, string[]>
}

export async function login(prevState: LoginFormState, formData: FormData): Promise<LoginFormState> {
    const username = String(formData.get('username') ?? '').trim()
    const password = String(formData.get('password') ?? '')

    if (!username || !password) {
        return { 
            error: 'Enter your username and password.',
            username 
        }
    }

    let response: Response

    try {
        response = await fetch(`${API_INTERNAL_BASE_URL}/api/auth/login`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', ...(await forwardedForHeader()) },
            body: JSON.stringify({ userName: username, password }),
            cache: 'no-store',
        })
    } catch {
        return { 
            error: 'We could not reach the server. Please try again shortly.', 
            username 
        }
    }

    if (!response.ok) {
        if (response.status === 401) {
            return { 
                error: 'Invalid username or password. After several failed attempts, you will need to wait a few minutes before trying again.',
                username 
            }
        }

        if (response.status === 429) {
            return {
                error: 'Too many attempts. Please wait a minute and try again.',
                username,
            }
        }

        const problem = await readJson<ProblemDetails & { codes?: string[] }>(response)

        if (response.status === 403 && problem?.codes?.includes('EmailNotConfirmed')) {
            return {
                error: 'Confirm your email address before signing in.',
                emailNotConfirmed: true,
                username,
            }
        }

        return {
            error: problem?.detail ?? problem?.title ?? 'Login failed. Please try again.',
            username,
        }
    }

    await forwardSetCookies(response)
    redirect("/log-success")
}

export async function logout(): Promise<void> {
    // End the session on the API too.
    try {
        await fetch(`${API_INTERNAL_BASE_URL}/api/auth/logout`, {
            method: 'POST',
            headers: { Cookie: await cookieHeader() },
            cache: 'no-store',
            redirect: 'manual',
        })
    } catch {
        // Ignored: the cookie is removed regardless.
    }

    // Delete the cookie(s) from the browser so the user is signed out on the frontend too.
    const cookieStore = await cookies()
    for (const { name } of cookieStore.getAll()) {
        if (name.startsWith(IDENTITY_COOKIE_PREFIX)) cookieStore.delete(name)
    }

    redirect("/")
}

export async function register(prevState: RegisterFormState, formData: FormData): Promise<RegisterFormState> {

    const values = {
        username: String(formData.get('username') ?? ""),
        email: String(formData.get('email') ?? ""),
        firstname: String(formData.get('firstname') ?? ""),
        lastname: String(formData.get('lastname') ?? ""),
        identitynumber: String(formData.get('identitynumber') ?? ""),
        phonenumber: String(formData.get('phonenumber') ?? ""),
        street: String(formData.get('street') ?? ""),
        suburb: String(formData.get('suburb') ?? ""),
        city: String(formData.get('city') ?? ""),
        province: String(formData.get('province') ?? ""),
        postalcode: String(formData.get('postalcode') ?? ""),
    }

    const validatedForm = RegisterFormScheme.safeParse(Object.fromEntries(formData));

    if (!validatedForm.success) {
        return {
            errors: validatedForm.error.flatten().fieldErrors,
            values,
        }
    }

    const { username, email, firstname, lastname, identitynumber, phonenumber, password, street, suburb, city, province, postalcode } = validatedForm.data

    let response: Response
    try {
        response = await fetch(`${API_INTERNAL_BASE_URL}/api/auth/register`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', ...(await forwardedForHeader()) },
            body: JSON.stringify({
                userName: username || undefined,
                email,
                firstName: firstname,
                lastName: lastname,
                identityNumber: identitynumber,
                phoneNumber: phonenumber,
                password,
                address: { street, suburb, city, province, postalCode: postalcode },
            }),
            cache: 'no-store',
        })
    } catch {
        return { 
            values, 
            message: 'We could not reach the server. Please try again shortly.' 
        }
    }

    if (!response.ok) {
        const body = await readJson<ProblemDetails | IdentityError[]>(response)

        // Identity failures (taken username, weak password...) come back as a bare array.
        // An already-registered email is not one of them: the API answers it like a new one and emails the owner.
        if (Array.isArray(body)) {
            const { fieldErrors, message } = mapIdentityErrors(body)
            return {
                errors: fieldErrors,
                values,
                message: Object.keys(fieldErrors).length ? undefined : message ?? 'Registration failed.',
            }
        }

        const problemErrors: RegisterFormErrors = fieldErrorsFrom(body, [...Object.keys(values), 'password'])

        return {
            errors: problemErrors,
            values,
            message: Object.keys(problemErrors).length
                ? undefined
                : body?.detail ?? body?.message ?? body?.title ?? 'Registration failed. Please try again.',
        }
    }

    redirect("/reg-success")
}

export async function forgotPassword(prevState: ForgotPasswordFormState, formData: FormData): Promise<ForgotPasswordFormState> {
    const email = String(formData.get('email') ?? '').trim()

    if (!z.email().safeParse(email).success) {
        return { error: 'Enter a valid email address.', email }
    }

    let response: Response

    try {
        response = await fetch(`${API_INTERNAL_BASE_URL}/api/auth/forgot-password`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', ...(await forwardedForHeader()) },
            body: JSON.stringify({ email }),
            cache: 'no-store',
        })
    } catch {
        return { error: 'We could not reach the server. Please try again shortly.', email }
    }

    // The API answers the same way whether or not an account uses this email.
    if (response.ok) {
        return { sent: true, email }
    }

    if (response.status === 429) {
        return { error: 'Too many attempts. Please wait a minute and try again.', email }
    }

    const problem = await readJson<ProblemDetails>(response)

    return {
        error: problem?.detail ?? problem?.title ?? 'We could not send the reset link. Please try again.',
        email,
    }
}

export async function resendConfirmation(prevState: ResendConfirmationFormState, formData: FormData): Promise<ResendConfirmationFormState> {
    const email = String(formData.get('email') ?? '').trim()

    if (!z.email().safeParse(email).success) {
        return { error: 'Enter a valid email address.', email }
    }

    let response: Response

    try {
        response = await fetch(`${API_INTERNAL_BASE_URL}/api/auth/resend-confirmation`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', ...(await forwardedForHeader()) },
            body: JSON.stringify({ email }),
            cache: 'no-store',
        })
    } catch {
        return { error: 'We could not reach the server. Please try again shortly.', email }
    }

    // The API answers the same way whether or not an account uses this email.
    if (response.ok) {
        return { sent: true, email }
    }

    if (response.status === 429) {
        return { error: 'Too many attempts. Please wait a minute and try again.', email }
    }

    const problem = await readJson<ProblemDetails>(response)

    return {
        error: problem?.detail ?? problem?.title ?? 'We could not send a new confirmation link. Please try again.',
        email,
    }
}

/**
 * Sets a new password using the email and token from the reset link.
 * They are bound to the action by the page (`resetPassword.bind(null, email, token)`) instead of being form fields.
 */
export async function resetPassword(email: string, token: string, prevState: ResetPasswordFormState, formData: FormData,): Promise<ResetPasswordFormState> {
    const validatedForm = ResetPasswordFormScheme.safeParse(Object.fromEntries(formData))

    if (!validatedForm.success) {
        return { errors: validatedForm.error.flatten().fieldErrors }
    }

    let response: Response

    try {
        const query = new URLSearchParams({ email, token })
        response = await fetch(`${API_INTERNAL_BASE_URL}/api/auth/reset-password?${query}`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', ...(await forwardedForHeader()) },
            body: JSON.stringify({ newPassword: validatedForm.data.password }),
            cache: 'no-store',
        })
    } catch {
        return { message: 'We could not reach the server. Please try again shortly.' }
    }

    if (response.ok) return { done: true }

    if (response.status === 429) {
        return { message: 'Too many attempts. Please wait a minute and try again.' }
    }

    // The API answers an unknown email the same way as a bad token.
    const problem = await readJson<ProblemDetails & { codes?: string[] }>(response)

    if (response.status === 400 && problem?.codes?.includes('InvalidToken')) return { invalidLink: true }

    return {
        message: problem?.detail ?? problem?.title ?? 'We could not reset your password. Please try again.',
    }
}

/** Saves corrected details for the signed-in user. The API takes the user from the session, so it can only change their own. */
export async function updateProfile(prevState: ProfileFormState, formData: FormData): Promise<ProfileFormState> {
    const values = Object.fromEntries(ProfileFormScheme.keyof().options.map((field) => [field, String(formData.get(field) ?? '')])) as ProfileFormValues

    const validatedForm = ProfileFormScheme.safeParse(values)

    if (!validatedForm.success) {
        return { errors: validatedForm.error.flatten().fieldErrors, values }
    }

    const { firstname, lastname, phonenumber, street, suburb, city, province, postalcode } = validatedForm.data

    let response: Response

    try {
        response = await fetch(`${API_INTERNAL_BASE_URL}/api/auth/me`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json', Cookie: await cookieHeader() },
            body: JSON.stringify({
                firstName: firstname,
                lastName: lastname,
                phoneNumber: phonenumber,
                address: { street, suburb, city, province, postalCode: postalcode },
            }),
            cache: 'no-store',
            redirect: 'manual',
        })
    } catch {
        return { values, message: 'We could not reach the server. Please try again shortly.' }
    }

    if (isSignedOutResponse(response)) redirect('/login')

    if (!response.ok) {
        const problem = await readJson<ProblemDetails>(response)
        const errors = fieldErrorsFrom(problem, Object.keys(values))

        return {
            errors,
            values,
            message: Object.keys(errors).length
                ? undefined
                : problem?.detail ?? problem?.title ?? 'We could not save your details. Please try again.',
        }
    }

    // Shows the new details on the profile and the new name in the header straight away.
    refresh()
    return { values, saved: true }
}

export async function changePassword(prevState: ChangePasswordFormState, formData: FormData): Promise<ChangePasswordFormState> {
    const validatedForm = ChangePasswordFormScheme.safeParse(Object.fromEntries(formData))

    if (!validatedForm.success) {
        return { errors: validatedForm.error.flatten().fieldErrors }
    }

    let response: Response

    try {
        response = await fetch(`${API_INTERNAL_BASE_URL}/api/auth/change-password`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', Cookie: await cookieHeader() },
            body: JSON.stringify({ currentPassword: validatedForm.data.currentpassword, newPassword: validatedForm.data.password }),
            cache: 'no-store',
            redirect: 'manual',
        })
    } catch {
        return { message: 'We could not reach the server. Please try again shortly.' }
    }

    if (isSignedOutResponse(response)) redirect('/login')

    if (response.ok) {
        // The API renews the session cookie with the new password, and the old one stops working.
        await forwardSetCookies(response)
        return { done: true }
    }

    const problem = await readJson<ProblemDetails & { codes?: string[] }>(response)

    if (problem?.codes?.includes('PasswordMismatch')) {
        return {
            errors: {
                currentpassword: ['Your current password is incorrect. After several failed attempts, you will need to wait a few minutes before trying again.'],
            },
        }
    }

    return {
        message: problem?.detail ?? problem?.title ?? 'We could not change your password. Please try again.',
    }
}

/**
 * The per-field errors of an API validation problem, for the given form fields. The API uses
 * PascalCase keys, and address errors arrive as `Address.Street`.
 */
function fieldErrorsFrom(problem: ProblemDetails | IdentityError[] | null, fields: string[]): Record<string, string[]> {
    const fieldErrors: Record<string, string[]> = {}
    if (!problem || Array.isArray(problem) || !problem.errors) return fieldErrors

    for (const [key, messages] of Object.entries(problem.errors)) {
        const field = key.toLowerCase().replace('address.', '')
        if (fields.includes(field)) fieldErrors[field] = messages
    }

    return fieldErrors
}

/**
 * The Identity cookie is issued to the server action, not the browser.
 * Re-issue it on the frontend response so the browser sends it to the frontend,
 * and server code can forward it to the API as this user.
 */
async function forwardSetCookies(response: Response): Promise<void> {
    const cookieStore = await cookies()

    for (const header of response.headers.getSetCookie()) {
        const [pair, ...attributes] = header.split(';').map((part) => part.trim())
        const separator = pair.indexOf('=')
        if (separator < 1) continue

        const name = pair.slice(0, separator)
        const value = pair.slice(separator + 1)
        const options: Parameters<typeof cookieStore.set>[2] = {}

        for (const attribute of attributes) {
            const [rawKey, ...rest] = attribute.split('=')
            const key = rawKey.toLowerCase()
            const attrValue = rest.join('=')

            if (key === 'path') options.path = attrValue
            else if (key === 'expires') options.expires = new Date(attrValue)
            else if (key === 'max-age') options.maxAge = Number(attrValue)
            else if (key === 'httponly') options.httpOnly = true
            else if (key === 'secure') options.secure = true
            else if (key === 'samesite') {
                const sameSite = attrValue.toLowerCase()
                if (sameSite === 'lax' || sameSite === 'strict' || sameSite === 'none') {
                    options.sameSite = sameSite
                }
            }
        }

        cookieStore.set(name, value, options)
    }
}

/** Maps ASP.NET Identity error codes onto the field they belong to. */
function mapIdentityErrors(errors: IdentityError[]): { fieldErrors: RegisterFormErrors; message?: string } {
    const fieldErrors: RegisterFormErrors = {}
    const unmapped: string[] = []

    for (const { code = '', description = '' } of errors) {
        if (code.startsWith('Password')) {
            fieldErrors.password = [...(fieldErrors.password ?? []), description]
        } else if (code === 'InvalidEmail') {
            fieldErrors.email = [...(fieldErrors.email ?? []), description]
        } else if (code === 'DuplicateUserName' || code === 'InvalidUserName') {
            fieldErrors.username = [...(fieldErrors.username ?? []), description]
        } else if (description) {
            unmapped.push(description)
        }
    }

    return { fieldErrors, message: unmapped.length ? unmapped.join(' ') : undefined }
}

/** Reads a JSON body without throwing on empty (e.g. bare 401) or non-JSON responses. */
async function readJson<T>(response: Response): Promise<T | null> {
    try {
        const text = await response.text()
        return text ? (JSON.parse(text) as T) : null
    } catch {
        return null
    }
}