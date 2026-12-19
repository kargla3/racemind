export type ApiErrorKind = 'http' | 'network' | 'timeout' | 'cancelled';

export class ApiError extends Error {
  public readonly kind: ApiErrorKind;
  public readonly status?: number;
  public readonly detail?: string;
  public readonly fieldErrors: Record<string, string[]>;

  public constructor(
    message: string,
    kind: ApiErrorKind,
    status?: number,
    fieldErrors: Record<string, string[]> = {},
    detail?: string,
  ) {
    super(message);
    this.name = 'ApiError';
    this.kind = kind;
    this.status = status;
    this.fieldErrors = fieldErrors;
    this.detail = detail;
  }
}
