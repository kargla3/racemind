export type AuthUser = { id: string; email: string };
export type AuthTokenResponse = {
  tokenType: string;
  accessToken: string;
  userId: string;
  expiresIn: number;
};
export type Credentials = { email: string; password: string };
