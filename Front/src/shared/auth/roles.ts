/**
 * Nombres de rol. Mismo texto que Back/src/ParcelFlow.BuildingBlocks.Application/Security/Roles.cs:
 * el JWT trae estos strings en el claim "role" y aquí se comparan tal cual.
 */
export const Roles = {
  Customer: 'Customer',
  Admin: 'Admin',
} as const

export type Role = (typeof Roles)[keyof typeof Roles]
