export type AuthUser = { id: string; email: string };
export type AuthTokenResponse = {
  tokenType: string;
  accessToken: string;
  expiresIn: number;
  refreshToken: string;
};
export type Credentials = { email: string; password: string };
