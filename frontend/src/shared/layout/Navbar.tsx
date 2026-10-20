import { Link, NavLink } from "react-router-dom";
import { Check, Flame } from "@phosphor-icons/react";
import { cn } from "@/shared/lib/utils";
import { useSessionStore } from "@/features/session/stores/useSessionStore";

function SessionArea() {
  const user = useSessionStore((state) => state.user);
  const logout = useSessionStore((state) => state.logout);
  const openModal = useSessionStore((state) => state.openModal);

  return (
    <div data-session-area className="flex items-center gap-4">
      {user ? (
        <>
          <span className="flex items-center gap-1.5">
            <Flame weight="bold" aria-hidden className="size-4 text-warning" />
            <span className="font-mono text-xs text-foreground">
              {user.currentStreak ?? 0}
            </span>
          </span>
          <span className="font-mono text-xs uppercase tracking-[0.08em] text-foreground">
            {user.nickname}
          </span>
          <button
            type="button"
            onClick={logout}
            className="font-mono text-xs uppercase tracking-[0.08em] text-muted-foreground transition-colors hover:text-foreground"
          >
            Log out
          </button>
        </>
      ) : (
        <button
          type="button"
          onClick={openModal}
          className="font-mono text-xs uppercase tracking-[0.08em] text-muted-foreground transition-colors hover:text-foreground"
        >
          Set nickname
        </button>
      )}
    </div>
  );
}

type NavbarProps = {
  className?: string;
};

export function Navbar({ className }: NavbarProps) {
  return (
    <header
      className={cn(
        "sticky top-0 z-50 h-[68px] border-b border-border bg-background",
        className,
      )}
    >
      <div className="mx-auto flex h-full w-full max-w-[1120px] items-center justify-between px-6">
        <Link
          to="/"
          className="flex items-center gap-2.5 text-[17px] font-semibold tracking-[-0.01em] text-foreground shrink-0"
        >
          <span className="grid size-[26px] place-items-center rounded-md bg-foreground text-background">
            <Check weight="bold" className="size-[15px]" />
          </span>
          PlacePrep
        </Link>
        <nav className="flex items-center gap-3 sm:gap-6 text-xs sm:text-sm font-medium">
          <NavLink
            to="/questions"
            className={({ isActive }) =>
              cn(
                "transition-colors hover:text-foreground",
                isActive
                  ? "font-semibold text-foreground"
                  : "text-muted-foreground",
              )
            }
          >
            Questions
          </NavLink>
          <NavLink
            to="/tests/new"
            className={({ isActive }) =>
              cn(
                "transition-colors hover:text-foreground",
                isActive
                  ? "font-semibold text-foreground"
                  : "text-muted-foreground",
              )
            }
          >
            Tests
          </NavLink>
          <NavLink
            to="/resources"
            className={({ isActive }) =>
              cn(
                "transition-colors hover:text-foreground",
                isActive
                  ? "font-semibold text-foreground"
                  : "text-muted-foreground",
              )
            }
          >
            Resources
          </NavLink>
          <NavLink
            to="/me/bookmarks"
            className={({ isActive }) =>
              cn(
                "transition-colors hover:text-foreground",
                isActive
                  ? "font-semibold text-foreground"
                  : "text-muted-foreground",
              )
            }
          >
            Bookmarks
          </NavLink>
        </nav>
        <SessionArea />
      </div>
    </header>
  );
}
