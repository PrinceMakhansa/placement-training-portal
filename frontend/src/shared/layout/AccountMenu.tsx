import { useEffect, useRef, useState, type KeyboardEvent } from "react";
import { Link } from "react-router-dom";
import {
  BookmarkSimple,
  CaretDown,
  Flame,
  Gear,
  SignOut,
} from "@phosphor-icons/react";
import { cn } from "@/shared/lib/utils";
import { navOverlayClass } from "@/shared/layout/nav-styles";
import { useSessionStore } from "@/features/session/stores/useSessionStore";

const ROW_CLASS =
  "flex w-full items-center gap-2.5 rounded-md px-2.5 py-2 text-left text-[13px] font-medium text-foreground transition-colors outline-none hover:bg-card focus-visible:bg-card focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:ring-inset";

export function AccountMenu() {
  const user = useSessionStore((state) => state.user);
  const logout = useSessionStore((state) => state.logout);
  const [open, setOpen] = useState(false);
  const wrapperRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const panelRef = useRef<HTMLDivElement>(null);
  const focusFirstOnOpen = useRef(false);

  useEffect(() => {
    if (!open) {
      return;
    }

    function handlePointerDown(event: PointerEvent) {
      if (!wrapperRef.current?.contains(event.target as Node)) {
        setOpen(false);
      }
    }

    function handleKeyDown(event: globalThis.KeyboardEvent) {
      if (event.key === "Escape") {
        setOpen(false);
        triggerRef.current?.focus();
      }
    }

    document.addEventListener("pointerdown", handlePointerDown);
    document.addEventListener("keydown", handleKeyDown);

    return () => {
      document.removeEventListener("pointerdown", handlePointerDown);
      document.removeEventListener("keydown", handleKeyDown);
    };
  }, [open]);

  useEffect(() => {
    if (!open || !focusFirstOnOpen.current) {
      return;
    }

    focusFirstOnOpen.current = false;
    panelRef.current?.querySelector<HTMLElement>("a,button")?.focus();
  }, [open]);

  if (!user || user.isGuest) {
    return null;
  }

  function handleTriggerKeyDown(event: KeyboardEvent<HTMLButtonElement>) {
    if (event.key === "ArrowDown") {
      event.preventDefault();
      focusFirstOnOpen.current = true;
      setOpen(true);
    }
  }

  function handleLogout() {
    setOpen(false);
    logout();
  }

  return (
    <div ref={wrapperRef} className="relative">
      <button
        ref={triggerRef}
        type="button"
        aria-expanded={open}
        aria-controls="account-menu"
        onClick={() => setOpen((value) => !value)}
        onKeyDown={handleTriggerKeyDown}
        className={cn(
          "flex h-9 max-w-[220px] items-center gap-2 rounded-lg pr-2 text-[13.5px] font-medium transition-colors outline-none focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:ring-offset-2 focus-visible:ring-offset-background",
          open ? "bg-secondary" : "hover:bg-secondary",
        )}
      >
        <span className="flex items-center gap-1.5 rounded-[4px] bg-primary/8 px-1.5 py-1 text-[13px] font-medium text-primary">
          <Flame weight="bold" aria-hidden className="size-3.5" />
          {user.currentStreak ?? 0}
        </span>
        <span className="truncate text-foreground">{user.nickname}</span>
        <CaretDown
          weight="bold"
          aria-hidden
          className={cn(
            "size-3 shrink-0 text-muted-foreground transition-transform duration-200",
            open && "-rotate-180",
          )}
        />
      </button>

      {open ? (
        <div
          ref={panelRef}
          id="account-menu"
          className="nav-panel-in absolute right-0 top-full z-50 w-[248px] pt-2"
        >
          <div className={navOverlayClass}>
            <div className="px-3.5 py-3">
              <p className="truncate text-[15px] font-semibold tracking-[-0.01em] text-foreground">
                {user.nickname}
              </p>
              <p className="mt-0.5 text-[13px] text-muted-foreground">
                {user.currentStreak ?? 0} day streak
              </p>
            </div>
            <div className="bg-secondary p-1.5">
              <Link to="/me/bookmarks" onClick={() => setOpen(false)} className={ROW_CLASS}>
                <BookmarkSimple weight="bold" aria-hidden className="size-4 text-muted-foreground" />
                Bookmarks
              </Link>
              <Link to="/admin/questions" onClick={() => setOpen(false)} className={ROW_CLASS}>
                <Gear weight="bold" aria-hidden className="size-4 text-muted-foreground" />
                Admin questions
              </Link>
              <button type="button" onClick={handleLogout} className={ROW_CLASS}>
                <SignOut weight="bold" aria-hidden className="size-4 text-muted-foreground" />
                Sign out
              </button>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  );
}
