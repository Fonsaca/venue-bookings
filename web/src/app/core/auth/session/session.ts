export interface CurrentUser {
  readonly id: string;
  readonly name: string;
  readonly email: string;
}

export interface Session {
  readonly token: string;
  readonly expiresAt: string;
  readonly user: CurrentUser;
}
