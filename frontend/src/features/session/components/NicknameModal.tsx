import { useRef, useState, type FormEvent } from "react";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/shared/ui/dialog";
import { createSession } from "@/features/session/api";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import {
  NICKNAME_MAX_LENGTH,
  validateNickname,
} from "@/features/session/validation";
import { ApiErrorCodes, toApiError } from "@/shared/api/errors";
import { cn } from "@/shared/lib/utils";

export function NicknameModal() {
  const isModalOpen = useSessionStore((state) => state.isModalOpen);
  const closeModal = useSessionStore((state) => state.closeModal);
  const setSession = useSessionStore((state) => state.setSession);

  const [nickname, setNickname] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    const validationError = validateNickname(nickname);
    if (validationError) {
      setError(validationError);
      return;
    }

    setError(null);
    setIsSubmitting(true);

    try {
      const created = await createSession(nickname);
      setSession(created);
    } catch (caught) {
      const err = toApiError(caught);
      if (err.status === 0 || err.code === ApiErrorCodes.networkError) {
        setError("Unable to connect to server. Please ensure the backend is running.");
      } else {
        setError(err.message);
      }
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <Dialog open={isModalOpen} onOpenChange={(open) => { if (!open) closeModal(); }}>
      <DialogContent
        showCloseButton={true}
        onOpenAutoFocus={(event) => {
          event.preventDefault();
          inputRef.current?.focus();
        }}
      >
        <DialogHeader>
          <p className="font-mono text-xs uppercase tracking-[0.12em] text-muted-foreground">
            Welcome
          </p>
          <DialogTitle className="font-serif text-3xl font-normal tracking-[-0.02em] text-foreground">
            Choose a nickname
          </DialogTitle>
          <DialogDescription className="text-sm text-muted-foreground">
            This is how you will appear on the leaderboard. No account, no email.
          </DialogDescription>
        </DialogHeader>
        <form className="grid gap-4" onSubmit={handleSubmit} noValidate>
          <div className="grid gap-2">
            <Input
              ref={inputRef}
              value={nickname}
              onChange={(event) => setNickname(event.target.value)}
              placeholder="your_nickname"
              autoComplete="off"
              spellCheck={false}
              aria-label="Nickname"
              aria-invalid={error !== null}
              aria-describedby={error ? "nickname-error" : undefined}
              maxLength={NICKNAME_MAX_LENGTH}
            />
            <p
              id="nickname-error"
              role="alert"
              aria-live="polite"
              className={cn(
                "min-h-4 text-xs text-destructive",
                error ? "opacity-100" : "opacity-0",
              )}
            >
              {error}
            </p>
          </div>
          <Button type="submit" disabled={isSubmitting}>
            {isSubmitting ? "Creating…" : "Start practising"}
          </Button>
        </form>
      </DialogContent>
    </Dialog>
  );
}
