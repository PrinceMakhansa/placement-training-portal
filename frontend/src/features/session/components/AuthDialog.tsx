import { useRef, useState, type FormEvent } from "react";
import { DiceFive, WarningCircle } from "@phosphor-icons/react";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/shared/ui/dialog";
import {
  createGuestSession,
  loginUser,
  registerUser,
  upgradeGuest,
} from "@/features/session/api";
import { generateRandomNickname } from "@/features/session/random-nickname";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import {
  NICKNAME_MAX_LENGTH,
  validateEmail,
  validateNickname,
  validatePassword,
  validateUsername,
} from "@/features/session/validation";
import { ApiErrorCodes, toApiError } from "@/shared/api/errors";
import { cn } from "@/shared/lib/utils";
import type { AuthDialogTab } from "@/features/session/types";

export function AuthDialog() {
  const isAuthDialogOpen = useSessionStore((state) => state.isAuthDialogOpen);
  const activeTab = useSessionStore((state) => state.authDialogTab);
  const setAuthDialogTab = useSessionStore((state) => state.setAuthDialogTab);
  const closeAuthDialog = useSessionStore((state) => state.closeAuthDialog);
  const setGuestSession = useSessionStore((state) => state.setGuestSession);
  const setUserSession = useSessionStore((state) => state.setUserSession);
  const currentUser = useSessionStore((state) => state.user);

  // Guest tab fields
  const [guestNickname, setGuestNickname] = useState(() => generateRandomNickname());
  const [guestError, setGuestError] = useState<string | null>(null);
  const [isGuestSubmitting, setIsGuestSubmitting] = useState(false);

  // Login tab fields
  const [loginUsername, setLoginUsername] = useState("");
  const [loginPassword, setLoginPassword] = useState("");
  const [loginError, setLoginError] = useState<string | null>(null);
  const [isLoginSubmitting, setIsLoginSubmitting] = useState(false);

  // Register tab fields
  const [registerUsername, setRegisterUsername] = useState(() => currentUser?.nickname ?? "");
  const [registerPassword, setRegisterPassword] = useState("");
  const [registerEmail, setRegisterEmail] = useState("");
  const [registerError, setRegisterError] = useState<string | null>(null);
  const [isRegisterSubmitting, setIsRegisterSubmitting] = useState(false);

  const guestInputRef = useRef<HTMLInputElement>(null);
  const loginInputRef = useRef<HTMLInputElement>(null);
  const registerInputRef = useRef<HTMLInputElement>(null);

  function handleRollRandom() {
    setGuestNickname(generateRandomNickname());
    setGuestError(null);
  }

  function handleTabChange(tab: AuthDialogTab) {
    setAuthDialogTab(tab);
    setGuestError(null);
    setLoginError(null);
    setRegisterError(null);
    if (tab === "register" && !registerUsername && currentUser?.nickname) {
      setRegisterUsername(currentUser.nickname);
    }
  }

  async function handleGuestSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const validationError = validateNickname(guestNickname);
    if (validationError) {
      setGuestError(validationError);
      return;
    }

    setGuestError(null);
    setIsGuestSubmitting(true);

    try {
      const result = await createGuestSession(guestNickname);
      setGuestSession(result);
    } catch (caught) {
      const err = toApiError(caught);
      if (err.status === 0 || err.code === ApiErrorCodes.networkError) {
        setGuestError("Unable to connect to server. Please ensure the backend is running.");
      } else {
        setGuestError(err.message);
      }
    } finally {
      setIsGuestSubmitting(false);
    }
  }

  async function handleLoginSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const usernameErr = validateUsername(loginUsername);
    if (usernameErr) {
      setLoginError(usernameErr);
      return;
    }

    const passwordErr = validatePassword(loginPassword);
    if (passwordErr) {
      setLoginError(passwordErr);
      return;
    }

    setLoginError(null);
    setIsLoginSubmitting(true);

    try {
      const result = await loginUser({
        username: loginUsername,
        password: loginPassword,
      });
      setUserSession(result);
    } catch (caught) {
      const err = toApiError(caught);
      if (err.status === 401 || err.code === ApiErrorCodes.unauthorized) {
        setLoginError("Invalid username or password.");
      } else if (err.status === 0 || err.code === ApiErrorCodes.networkError) {
        setLoginError("Unable to connect to server. Please ensure the backend is running.");
      } else {
        setLoginError(err.message);
      }
    } finally {
      setIsLoginSubmitting(false);
    }
  }

  async function handleRegisterSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const usernameErr = validateUsername(registerUsername);
    if (usernameErr) {
      setRegisterError(usernameErr);
      return;
    }

    const passwordErr = validatePassword(registerPassword);
    if (passwordErr) {
      setRegisterError(passwordErr);
      return;
    }

    const emailErr = validateEmail(registerEmail);
    if (emailErr) {
      setRegisterError(emailErr);
      return;
    }

    setRegisterError(null);
    setIsRegisterSubmitting(true);

    try {
      // If user currently has an active guest session, upgrade it so attempts are retained!
      let result;
      if (currentUser?.isGuest) {
        result = await upgradeGuest({
          username: registerUsername,
          password: registerPassword,
          email: registerEmail || undefined,
        });
      } else {
        result = await registerUser({
          username: registerUsername,
          password: registerPassword,
          email: registerEmail || undefined,
        });
      }

      setUserSession(result);
    } catch (caught) {
      const err = toApiError(caught);
      if (err.status === 409 || err.code === ApiErrorCodes.nicknameTaken) {
        setRegisterError("This username is already taken. Please pick another one.");
      } else if (err.status === 0 || err.code === ApiErrorCodes.networkError) {
        setRegisterError("Unable to connect to server. Please ensure the backend is running.");
      } else {
        setRegisterError(err.message);
      }
    } finally {
      setIsRegisterSubmitting(false);
    }
  }

  const isUpgrading = Boolean(currentUser?.isGuest);

  return (
    <Dialog
      open={isAuthDialogOpen}
      onOpenChange={(open) => {
        if (!open) closeAuthDialog();
      }}
    >
      <DialogContent
        showCloseButton={true}
        className="sm:max-w-md"
        onOpenAutoFocus={(event) => {
          event.preventDefault();
          if (activeTab === "guest") guestInputRef.current?.focus();
          else if (activeTab === "login") loginInputRef.current?.focus();
          else registerInputRef.current?.focus();
        }}
      >
        <DialogHeader>
          <p className="font-mono text-xs text-muted-foreground uppercase tracking-wider">
            Identity & Practice
          </p>
          <DialogTitle className="font-serif text-2xl font-normal tracking-[-0.02em] text-foreground sm:text-3xl">
            {activeTab === "guest"
              ? "Start Guest Practice"
              : activeTab === "login"
                ? "Sign in to PlacePrep"
                : isUpgrading
                  ? "Save to Permanent Account"
                  : "Create an Account"}
          </DialogTitle>
          <DialogDescription className="text-sm text-muted-foreground">
            {activeTab === "guest"
              ? "Practice freely without credentials. Session is scoped strictly to this browser tab."
              : activeTab === "login"
                ? "Access your saved test history, bookmarks, and leaderboard ranking."
                : isUpgrading
                  ? "Upgrade your session now to keep your attempts and claim your leaderboard spot."
                  : "Save your test scores, maintain practice streaks, and compete on the leaderboard."}
          </DialogDescription>
        </DialogHeader>

        {/* Tab switcher */}
        <div className="grid grid-cols-3 gap-1 rounded-lg bg-secondary p-1 text-center text-xs font-medium text-muted-foreground">
          <button
            type="button"
            onClick={() => handleTabChange("guest")}
            className={cn(
              "rounded-md py-1.5 transition-all outline-none",
              activeTab === "guest"
                ? "bg-background text-foreground shadow-xs font-semibold"
                : "hover:text-foreground",
            )}
          >
            Quick Guest
          </button>
          <button
            type="button"
            onClick={() => handleTabChange("login")}
            className={cn(
              "rounded-md py-1.5 transition-all outline-none",
              activeTab === "login"
                ? "bg-background text-foreground shadow-xs font-semibold"
                : "hover:text-foreground",
            )}
          >
            Sign In
          </button>
          <button
            type="button"
            onClick={() => handleTabChange("register")}
            className={cn(
              "rounded-md py-1.5 transition-all outline-none",
              activeTab === "register"
                ? "bg-background text-foreground shadow-xs font-semibold"
                : "hover:text-foreground",
            )}
          >
            {isUpgrading ? "Save Account" : "Create Account"}
          </button>
        </div>

        {/* Informative Note */}
        <div className="rounded-lg border border-border/80 bg-secondary/50 p-3 text-[12.5px] leading-relaxed text-muted-foreground">
          <span className="font-medium text-foreground">Note: </span>
          Guest sessions disappear when this tab closes. Permanent accounts save your streak, bookmarks, and leaderboard ranking.
        </div>

        {/* Quick Guest Form */}
        {activeTab === "guest" && (
          <form className="grid gap-3.5" onSubmit={handleGuestSubmit} noValidate>
            <div className="grid gap-1.5">
              <label
                htmlFor="guest-nickname-input"
                className="text-xs font-medium text-foreground"
              >
                Guest Handle
              </label>
              <div className="flex gap-2">
                <Input
                  id="guest-nickname-input"
                  ref={guestInputRef}
                  value={guestNickname}
                  onChange={(event) => setGuestNickname(event.target.value)}
                  placeholder="e.g. BinaryFalcon_42"
                  autoComplete="off"
                  spellCheck={false}
                  maxLength={NICKNAME_MAX_LENGTH}
                  className="font-mono text-sm"
                  aria-invalid={guestError !== null}
                />
                <Button
                  type="button"
                  variant="outline"
                  onClick={handleRollRandom}
                  className="shrink-0 gap-1.5 px-3"
                  title="Generate another handle"
                >
                  <DiceFive weight="bold" className="size-4" />
                  <span>Roll</span>
                </Button>
              </div>
              {guestError && (
                <p
                  role="alert"
                  className="flex items-center gap-1 text-xs text-destructive"
                >
                  <WarningCircle weight="bold" className="size-3.5 shrink-0" />
                  <span>{guestError}</span>
                </p>
              )}
            </div>

            <Button
              type="submit"
              disabled={isGuestSubmitting}
              className="mt-1 w-full"
            >
              {isGuestSubmitting ? "Starting…" : "Start Guest Practice (This Tab Only)"}
            </Button>
          </form>
        )}

        {/* Sign In Form */}
        {activeTab === "login" && (
          <form className="grid gap-3.5" onSubmit={handleLoginSubmit} noValidate>
            <div className="grid gap-1.5">
              <label
                htmlFor="login-username-input"
                className="text-xs font-medium text-foreground"
              >
                Username
              </label>
              <Input
                id="login-username-input"
                ref={loginInputRef}
                value={loginUsername}
                onChange={(event) => setLoginUsername(event.target.value)}
                placeholder="your_handle"
                autoComplete="username"
                spellCheck={false}
                maxLength={NICKNAME_MAX_LENGTH}
              />
            </div>

            <div className="grid gap-1.5">
              <label
                htmlFor="login-password-input"
                className="text-xs font-medium text-foreground"
              >
                Password
              </label>
              <Input
                id="login-password-input"
                type="password"
                value={loginPassword}
                onChange={(event) => setLoginPassword(event.target.value)}
                placeholder="••••••••"
                autoComplete="current-password"
              />
            </div>

            {loginError && (
              <p
                role="alert"
                className="flex items-center gap-1 text-xs text-destructive"
              >
                <WarningCircle weight="bold" className="size-3.5 shrink-0" />
                <span>{loginError}</span>
              </p>
            )}

            <Button
              type="submit"
              disabled={isLoginSubmitting}
              className="mt-1 w-full"
            >
              {isLoginSubmitting ? "Signing in…" : "Sign In"}
            </Button>

            <p className="text-center text-xs text-muted-foreground">
              Don&apos;t have an account?{" "}
              <button
                type="button"
                onClick={() => handleTabChange("register")}
                className="font-medium text-primary underline underline-offset-4 hover:text-primary-hover"
              >
                Create one
              </button>
            </p>
          </form>
        )}

        {/* Create / Upgrade Account Form */}
        {activeTab === "register" && (
          <form className="grid gap-3.5" onSubmit={handleRegisterSubmit} noValidate>
            <div className="grid gap-1.5">
              <label
                htmlFor="register-username-input"
                className="text-xs font-medium text-foreground"
              >
                Username
              </label>
              <Input
                id="register-username-input"
                ref={registerInputRef}
                value={registerUsername}
                onChange={(event) => setRegisterUsername(event.target.value)}
                placeholder="choose_a_username"
                autoComplete="username"
                spellCheck={false}
                maxLength={NICKNAME_MAX_LENGTH}
              />
            </div>

            <div className="grid gap-1.5">
              <label
                htmlFor="register-password-input"
                className="text-xs font-medium text-foreground"
              >
                Password (min. 6 characters)
              </label>
              <Input
                id="register-password-input"
                type="password"
                value={registerPassword}
                onChange={(event) => setRegisterPassword(event.target.value)}
                placeholder="••••••••"
                autoComplete="new-password"
              />
            </div>

            <div className="grid gap-1.5">
              <label
                htmlFor="register-email-input"
                className="text-xs font-medium text-foreground"
              >
                Email <span className="text-muted-foreground font-normal">(optional)</span>
              </label>
              <Input
                id="register-email-input"
                type="email"
                value={registerEmail}
                onChange={(event) => setRegisterEmail(event.target.value)}
                placeholder="student@example.com"
                autoComplete="email"
              />
            </div>

            {registerError && (
              <p
                role="alert"
                className="flex items-center gap-1 text-xs text-destructive"
              >
                <WarningCircle weight="bold" className="size-3.5 shrink-0" />
                <span>{registerError}</span>
              </p>
            )}

            <Button
              type="submit"
              disabled={isRegisterSubmitting}
              className="mt-1 w-full"
            >
              {isRegisterSubmitting
                ? "Saving…"
                : isUpgrading
                  ? "Save Account & Keep Attempts"
                  : "Create Permanent Account"}
            </Button>

            <p className="text-center text-xs text-muted-foreground">
              Already have an account?{" "}
              <button
                type="button"
                onClick={() => handleTabChange("login")}
                className="font-medium text-primary underline underline-offset-4 hover:text-primary-hover"
              >
                Sign in
              </button>
            </p>
          </form>
        )}
      </DialogContent>
    </Dialog>
  );
}
