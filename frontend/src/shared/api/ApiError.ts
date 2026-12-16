export type ApiErrorKind = 'http' | 'network' | 'timeout' | 'cancelled';

export class ApiError extends Error {
  public readonly kind: ApiErrorKind;
  public readonly status?: number;
  public readonly fieldErrors: Record<string, string[]>;

  public constructor(
    message: string,
    kind: ApiErrorKind,
    status?: number,
    fieldErrors: Record<string, string[]> = {},
  ) {
    super(message);
    this.name = 'ApiError';
    this.kind = kind;
    this.status = status;
    this.fieldErrors = fieldErrors;
  }
}
