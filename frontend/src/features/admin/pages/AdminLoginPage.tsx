import { useState, type FormEvent, useEffect } from "react";
import { useSearchParams } from "react-router-dom";
import { useNavigate } from "react-router-dom";
import { loginAdmin } from "@/features/admin/api";
import { useAdminStore } from "@/features/admin/stores/useAdminStore";
import { toApiError } from "@/shared/api/errors";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
import { Label } from "@/shared/ui/label";
import { Reveal } from "@/shared/motion/Reveal";

export function AdminLoginPage() {
  const navigate = useNavigate();
  const isAuthenticated = useAdminStore((state) => state.isAuthenticated);
  const login = useAdminStore((state) => state.login);

  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [searchParams] = useSearchParams();
  const sessionExpired = searchParams.get("expired") === "1";
  const [error, setError] = useState<string | null>(() => sessionExpired ? "Your admin session expired. Please sign in again." : null);
  const [isLoading, setIsLoading] = useState(false);

  useEffect(() => {
    if (isAuthenticated) {
      navigate("/admin", { replace: true });
    }
  }, [isAuthenticated, navigate]);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    const trimmedUsername = username.trim();
    if (!trimmedUsername || !password) {
      setError("Please enter both username and password.");
      return;
    }

    setIsLoading(true);
    setError(null);

    try {
      const response = await loginAdmin(trimmedUsername, password);
      login(response.token, response.expiresIn);
      navigate("/admin", { replace: true });
    } catch (err) {
      const apiError = toApiError(err);
      if (apiError.status === 401) {
        setError("Invalid username or password.");
      } else {
        setError(apiError.message || "Unable to sign in. Please try again.");
      }
    } finally {
      setIsLoading(false);
    }
  }

  return (
    <div className="mx-auto grid min-h-[calc(100svh-72px)] w-full max-w-[1200px] items-center gap-12 px-5 py-16 sm:px-8 lg:grid-cols-[1fr_420px] lg:gap-24">
      <div>
        <Reveal className="border-t border-foreground pt-6">
          <p className="font-mono text-[13px] text-primary">Administration</p>
        </Reveal>
        <Reveal index={1}>
          <h1 className="mt-4 max-w-[9ch] font-serif text-[clamp(56px,8vw,100px)] leading-[0.92] tracking-[-0.03em]">
            Admin <em className="italic">portal.</em>
          </h1>
        </Reveal>
        <Reveal index={2}>
          <p className="mt-6 max-w-[40ch] text-[17px] leading-[1.6] text-body">
            Sign in to manage the question bank and the resource library.
          </p>
        </Reveal>
        <Reveal index={3}>
          <p className="mt-10 font-mono text-[12.5px] text-muted-foreground">
            Restricted area · activity is tied to the admin session
          </p>
        </Reveal>
      </div>

      <Reveal index={2}>
        <div className="rounded-xl border border-border bg-card p-7 sm:p-8">
          <p className="font-mono text-[12.5px] text-muted-foreground">
            Sign in
          </p>
          <form onSubmit={handleSubmit} className="mt-5 space-y-5">
            {error && (
              <div
                role="alert"
                className="border-l-2 border-danger bg-danger-bg px-3.5 py-2.5 text-sm text-danger"
              >
                {error}
              </div>
            )}

            <div className="space-y-2">
              <Label
                htmlFor="admin-username"
                className="font-mono text-[11.5px] text-muted-foreground"
              >
                Username
              </Label>
              <Input
                id="admin-username"
                name="username"
                type="text"
                autoComplete="username"
                value={username}
                onChange={(e) => setUsername(e.target.value)}
                placeholder="admin"
                disabled={isLoading}
                required
              />
            </div>

            <div className="space-y-2">
              <Label
                htmlFor="admin-password"
                className="font-mono text-[11.5px] text-muted-foreground"
              >
                Password
              </Label>
              <Input
                id="admin-password"
                name="password"
                type="password"
                autoComplete="current-password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                disabled={isLoading}
                required
              />
            </div>

            <Button type="submit" disabled={isLoading} className="w-full">
              {isLoading ? "Signing in..." : "Sign in"}
            </Button>
          </form>
        </div>
      </Reveal>
    </div>
  );
}
