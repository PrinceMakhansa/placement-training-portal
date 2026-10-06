import { apiClient } from "@/shared/api/client";
import type { AdminLoginRequest, AdminLoginResponse } from "@/features/admin/types";

type Envelope<T> = {
  data: T;
};

export async function loginAdmin(
  credentials: AdminLoginRequest,
): Promise<AdminLoginResponse>;
export async function loginAdmin(
  username: string,
  password: string,
): Promise<AdminLoginResponse>;
export async function loginAdmin(
  usernameOrCredentials: string | AdminLoginRequest,
  password?: string,
): Promise<AdminLoginResponse> {
  const payload: AdminLoginRequest =
    typeof usernameOrCredentials === "string"
      ? { username: usernameOrCredentials, password: password ?? "" }
      : usernameOrCredentials;

  const response = await apiClient.post<Envelope<AdminLoginResponse>>(
    "/auth/login",
    payload,
  );

  return response.data.data;
}
