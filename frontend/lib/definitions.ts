import * as z from 'zod'

/**
 * Mirrors backend/Helpers/IdentityNumberParser.cs: YYMMDD + 4 digits + [01] + 2 digits.
 * A two-digit year greater than the current YY is read as 19YY, otherwise 20YY.
 */
export function getBirthDateFromIdNumber(id: string): Date | null {
    if (!/^\d{13}$/.test(id)) return null

    const yy = Number(id.slice(0, 2))
    const month = Number(id.slice(2, 4))
    const day = Number(id.slice(4, 6))
    if (id[10] !== '0' && id[10] !== '1') return null

    const currentYY = new Date().getFullYear() % 100
    const year = yy > currentYY ? 1900 + yy : 2000 + yy
    const date = new Date(year, month - 1, day)

    if (date.getFullYear() !== year || date.getMonth() !== month - 1 || date.getDate() !== day) {
        return null
    }
    return date
}

export function isAtLeast18(birthDate: Date): boolean {
    const cutoff = new Date()
    cutoff.setFullYear(cutoff.getFullYear() - 18)
    return birthDate <= cutoff
}

/** The password rules shared by registration and password reset. Each message completes "Password must …". */
export const PasswordRulesScheme = z.string()
    .min(8, { error: 'be at least 8 characters long' })
    .regex(/[A-Z]/, { error: 'contain an uppercase letter' })
    .regex(/[a-z]/, { error: 'contain a lowercase letter' })
    .regex(/[0-9]/, { error: 'contain a number' })
    .regex(/[^a-zA-Z0-9]/, { error: 'contain a special character' })

export const ResetPasswordFormScheme = z
    .object({
        password: PasswordRulesScheme,
        confirmpassword: z.string(),
    })
    .refine((data) => data.password === data.confirmpassword, {
        path: ['confirmpassword'],
        error: 'Passwords do not match.',
    })

/** The codes of backend/Models/Enums/Provinces.cs and the names voters see. */
export const PROVINCES = {
    EC: 'Eastern Cape',
    FS: 'Free State',
    GP: 'Gauteng',
    KZN: 'KwaZulu-Natal',
    LP: 'Limpopo',
    MP: 'Mpumalanga',
    NW: 'North West',
    NC: 'Northern Cape',
    WC: 'Western Cape',
} as const

export type ProvinceCode = keyof typeof PROVINCES

/** A required line of the address, limited like the database column. */
function addressLine(label: string) {
    return z.string().trim()
        .min(1, { error: `${label} is required.` })
        .max(128, { error: `${label} must be 128 characters or fewer.` })
}

/** Letters and accents of any alphabet, with at least one letter. \u2019 is the curly apostrophe that phones insert. */
const NAME_PATTERN = /^[\s'\u2019\-]*\p{L}[\p{L}\p{M}\s'\u2019\-]*$/u

/** The details a voter gives at registration and can correct later on their profile. */
const personalDetailFields = {
    firstname: z.string().trim().min(2, { error: 'First name must be at least 2 characters long.' })
        .regex(NAME_PATTERN, { error: 'First name can only contain letters, spaces, hyphens and apostrophes.' }),
    lastname: z.string().trim().min(2, { error: 'Last name must be at least 2 characters long.' })
        .regex(NAME_PATTERN, { error: 'Last name can only contain letters, spaces, hyphens and apostrophes.' }),
    phonenumber: z.string().trim()
        .regex(/^\d{10}$/, { error: 'Phone number must be 10 digits.' }),
    street: addressLine('Street address'),
    suburb: addressLine('Suburb'),
    city: addressLine('City'),
    province: z.enum(Object.keys(PROVINCES) as [ProvinceCode, ...ProvinceCode[]], { error: 'Select your province.' }),
    postalcode: z.string().trim()
        .regex(/^\d{4}$/, { error: 'Postal code must be 4 digits.' }),
}

export const RegisterFormScheme = z
    .object({
        ...personalDetailFields,
        username: z.string().trim()
            .refine((username) => username === '' || username.length >= 3, { error: 'Username must be at least 3 characters long.' }),
        email: z.email({ error: 'Please enter a valid email address.' }).trim(),
        identitynumber: z.string().trim()
            .regex(/^\d{13}$/, { error: 'ID number must be exactly 13 digits.' })
            .refine((id) => !/^\d{13}$/.test(id) || getBirthDateFromIdNumber(id) !== null, {
                error: 'ID number must start with a valid birth date (YYMMDD).',
            })
            .refine((id) => {
                const birthDate = getBirthDateFromIdNumber(id)
                return birthDate === null || isAtLeast18(birthDate)
            }, { error: 'You must be at least 18 years old to register.' }),
        password: PasswordRulesScheme,
        confirmpassword: z.string(),
    })
    .refine((data) => data.password === data.confirmpassword, {
        path: ['confirmpassword'],
        error: 'Passwords do not match.',
    })
    .refine((data) => !data.username.includes('@') || data.username.toLowerCase() === data.email.toLowerCase(), {
        path: ['username'],
        error: "Your username can't be an email address other than the one you're registering with.",
    })

export const ProfileFormScheme = z.object(personalDetailFields)

export type ProfileFormValues = Record<keyof typeof personalDetailFields, string>

export type ProfileFormState = {
    errors?: Partial<Record<keyof ProfileFormValues, string[]>>
    values: ProfileFormValues
    message?: string
    /** True once the API has saved the details. */
    saved?: boolean
}

export const ChangePasswordFormScheme = z
    .object({
        currentpassword: z.string().min(1, { error: 'Enter your current password.' }),
        password: PasswordRulesScheme,
        confirmpassword: z.string(),
    })
    .refine((data) => data.password === data.confirmpassword, {
        path: ['confirmpassword'],
        error: 'Passwords do not match.',
    })

export type ChangePasswordFormState = {
    errors?: { currentpassword?: string[]; password?: string[]; confirmpassword?: string[] }
    message?: string
    /** The password was changed. */
    done?: boolean
}

export type RegisterFormErrors = {
    username?: string[]
    email?: string[]
    firstname?: string[]
    lastname?: string[]
    identitynumber?: string[]
    phonenumber?: string[]
    street?: string[]
    suburb?: string[]
    city?: string[]
    province?: string[]
    postalcode?: string[]
    password?: string[]
    confirmpassword?: string[]
}

export type RegisterFormState = {
    errors?: RegisterFormErrors
    values: {
        username: string
        email: string
        firstname: string
        lastname: string
        identitynumber: string
        phonenumber: string
        street: string
        suburb: string
        city: string
        province: string
        postalcode: string
    }
    message?: string
}

export type LoginFormState = {
    error?: string
    message?: string
    username?: string
    /** Sign-in was refused because the account's email is not confirmed yet. */
    emailNotConfirmed?: boolean
}

export type ResendConfirmationFormState = {
    error?: string
    email?: string
    /** True once the request is accepted; the form then shows the "check your email" view. */
    sent?: boolean
}

export type ForgotPasswordFormState = {
    error?: string
    email?: string
    /** True once the request is accepted; the form then shows the "check your email" view. */
    sent?: boolean
}

export type ResetPasswordFormState = {
    errors?: { password?: string[]; confirmpassword?: string[] }
    message?: string
    /** The link in the email is invalid, expired or already used. */
    invalidLink?: boolean
    /** The password was changed. */
    done?: boolean
}

export type PartyDefinition = {
  id: number
  partyName?: string
  name?: string
  partyAbbreviation?: string | number
  partyUrl?: string | null
  logoUrl?: string | null
}
