import axios from "axios";

export type ApiErrorBody = {
  code: string;
  message: string;
};

export const ApiErrorCodes = {
  validationError: "VALIDATION_ERROR",
  unauthorized: "UNAUTHORIZED",
  nicknameTaken: "NICKNAME_TAKEN",
  networkError: "NETWORK_ERROR",
  unknownError: "UNKNOWN_ERROR",
} as const;

export class ApiError extends Error {
  readonly code: string;
  readonly status: number;

  constructor(code: string, message: string, status: number) {
    super(message);
    this.name = "ApiError";
    this.code = code;
    this.status = status;
  }
}

export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) {
    return error;
  }

  if (axios.isAxiosError(error)) {
    const status = error.response?.status ?? 0;
    const body = error.response?.data as { error?: Partial<ApiErrorBody> } | undefined;
    const code =
      body?.error?.code ??
      (status === 0 ? ApiErrorCodes.networkError : ApiErrorCodes.unknownError);
    const message =
      body?.error?.message ?? error.message ?? "Something went wrong.";

    return new ApiError(code, message, status);
  }

  if (error instanceof Error) {
    return new ApiError(ApiErrorCodes.unknownError, error.message, 0);
  }

  return new ApiError(ApiErrorCodes.unknownError, "Something went wrong.", 0);
}
