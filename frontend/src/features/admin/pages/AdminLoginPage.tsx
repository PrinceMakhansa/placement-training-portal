import { useState, type FormEvent, useEffect } from "react";
import { useNavigate } from "react-router-dom";
import { loginAdmin } from "@/features/admin/api";
import { useAdminStore } from "@/features/admin/stores/useAdminStore";
import { toApiError } from "@/shared/api/errors";
import { Button } from "@/shared/ui/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/shared/ui/card";
import { Input } from "@/shared/ui/input";
import { Label } from "@/shared/ui/label";

export function AdminLoginPage() {
  const navigate = useNavigate();
  const isAuthenticated = useAdminStore((state) => state.isAuthenticated);
  const login = useAdminStore((state) => state.login);

  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);

  useEffect(() => {
    if (isAuthenticated) {
      navigate("/admin/questions", { replace: true });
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
      login(response.token);
      navigate("/admin/questions", { replace: true });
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
    <div className="flex min-h-[calc(100vh-68px)] items-center justify-center px-4 py-12">
      <Card className="w-full max-w-[420px] border-border bg-card shadow-xs">
        <CardHeader className="space-y-1.5 pb-2">
          <p className="font-mono text-xs uppercase tracking-[0.12em] text-muted-foreground">
            Administration
          </p>
          <CardTitle className="font-serif text-3xl font-medium tracking-[-0.02em] text-foreground">
            Admin Portal
          </CardTitle>
          <CardDescription className="text-sm text-muted-foreground">
            Sign in to manage the question bank and portal resources.
          </CardDescription>
        </CardHeader>

        <CardContent>
          <form onSubmit={handleSubmit} className="space-y-4">
            {error && (
              <div
                role="alert"
                className="rounded-md border border-danger/20 bg-danger-bg px-3.5 py-2.5 text-sm text-danger"
              >
                {error}
              </div>
            )}

            <div className="space-y-2">
              <Label
                htmlFor="admin-username"
                className="font-mono text-xs uppercase tracking-[0.08em] text-foreground"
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
                className="font-mono text-xs uppercase tracking-[0.08em] text-foreground"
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

            <Button
              type="submit"
              disabled={isLoading}
              className="mt-2 w-full font-sans font-medium"
            >
              {isLoading ? "Signing in..." : "Sign in"}
            </Button>
          </form>
        </CardContent>
      </Card>
    </div>
  );
}
