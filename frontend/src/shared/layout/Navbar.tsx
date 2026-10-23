import { useCallback, useEffect, useRef, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { Check, List, X } from "@phosphor-icons/react";
import { cn } from "@/shared/lib/utils";
import { NavMenu } from "@/shared/layout/NavMenu";
import { AccountMenu } from "@/shared/layout/AccountMenu";
import { MobileNav } from "@/shared/layout/MobileNav";
import { navLinkClass } from "@/shared/layout/nav-styles";
import {
  NAV_GROUPS,
  isGroupActive,
} from "@/shared/layout/nav-config";
import { useSessionStore } from "@/features/session/stores/useSessionStore";

export type NavbarVariant = "app" | "marketing";

type NavbarProps = {
  variant?: NavbarVariant;
  className?: string;
};

function Brand({ marketing }: { marketing: boolean }) {
  const content = (
    <>
      <span className="grid size-[26px] place-items-center rounded-md bg-foreground text-background">
        <Check weight="bold" aria-hidden className="size-[15px]" />
      </span>
      <span className="text-[17px] font-semibold tracking-[-0.01em] text-foreground">
        PlacePrep
      </span>
    </>
  );

  const className =
    "mr-2 flex shrink-0 items-center gap-2.5 rounded-[5px] outline-none focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:ring-offset-4 focus-visible:ring-offset-background";

  if (marketing) {
    return (
      <a href="#top" className={className}>
        {content}
      </a>
    );
  }

  return (
    <Link to="/" className={className}>
      {content}
    </Link>
  );
}

function SessionArea() {
  const user = useSessionStore((state) => state.user);
  const openModal = useSessionStore((state) => state.openModal);

  if (!user) {
    return (
      <button
        type="button"
        onClick={openModal}
        className="h-8 rounded-[5px] bg-foreground px-3.5 text-[13px] font-medium text-background transition-[background-color,transform] outline-none hover:bg-primary-hover focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:ring-offset-2 focus-visible:ring-offset-background active:scale-[0.98]"
      >
        Set nickname
      </button>
    );
  }

  return (
    <div className="flex items-center gap-2">
      <Link
        to="/tests/new"
        className="flex h-8 items-center rounded-[5px] bg-foreground px-3.5 text-[13px] font-medium text-background transition-[background-color,transform] outline-none hover:bg-primary-hover focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:ring-offset-2 focus-visible:ring-offset-background active:scale-[0.98]"
      >
        Start a test
      </Link>
      <AccountMenu />
    </div>
  );
}

function MarketingAction() {
  const status = useSessionStore((state) => state.status);
  const openModal = useSessionStore((state) => state.openModal);
  const navigate = useNavigate();

  function handleStartPracticing() {
    if (status === "authenticated") {
      navigate("/tests");
    } else {
      openModal();
    }
  }

  return (
    <button
      type="button"
      onClick={handleStartPracticing}
      className="h-9 shrink-0 rounded-[5px] bg-primary px-4 text-[13.5px] font-medium text-primary-foreground transition-[background-color,transform] outline-none hover:bg-primary-hover focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:ring-offset-2 focus-visible:ring-offset-background active:scale-[0.98]"
    >
      Start practicing
    </button>
  );
}

export function Navbar({ variant = "app", className }: NavbarProps) {
  const marketing = variant === "marketing";
  const { pathname } = useLocation();
  const [openId, setOpenId] = useState<string | null>(null);
  const [mobileOpen, setMobileOpen] = useState(false);
  const [elevated, setElevated] = useState(false);
  const menuButtonRef = useRef<HTMLButtonElement>(null);

  const closeMenu = useCallback(() => setOpenId(null), []);
  const closeMobile = useCallback(() => setMobileOpen(false), []);

  const [lastPath, setLastPath] = useState(pathname);
  if (lastPath !== pathname) {
    setLastPath(pathname);
    setOpenId(null);
    setMobileOpen(false);
  }

  useEffect(() => {
    if (!mobileOpen) {
      return;
    }

    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";

    function handleKeyDown(event: globalThis.KeyboardEvent) {
      if (event.key === "Escape") {
        setMobileOpen(false);
        menuButtonRef.current?.focus();
      }
    }

    document.addEventListener("keydown", handleKeyDown);

    return () => {
      document.body.style.overflow = previousOverflow;
      document.removeEventListener("keydown", handleKeyDown);
    };
  }, [mobileOpen]);

  useEffect(() => {
    function handleScroll() {
      setElevated(window.scrollY > 8);
    }

    handleScroll();
    window.addEventListener("scroll", handleScroll, { passive: true });
    return () => window.removeEventListener("scroll", handleScroll);
  }, []);

  useEffect(() => {
    const media = window.matchMedia("(min-width: 1024px)");

    function handleChange(event: MediaQueryListEvent) {
      if (event.matches) {
        setMobileOpen(false);
      }
    }

    media.addEventListener("change", handleChange);
    return () => media.removeEventListener("change", handleChange);
  }, []);

  return (
    <header
      className={cn(
        "sticky top-0 z-50 bg-card transition-shadow duration-200",
        elevated && "shadow-[0_10px_28px_-24px_rgba(17,17,17,0.5)]", // taste-skill-ignore — the sticky bar only, once content is under it
        className,
      )}
    >
      <div className="mx-auto flex h-[68px] w-full max-w-[1120px] items-center px-5 sm:px-6">
        <Brand marketing={marketing} />

        {marketing ? (
          <nav aria-label="Main" className="ml-3 hidden items-center gap-0.5 lg:flex">
            <NavMenu
              label="Features"
              groups={NAV_GROUPS}
              multi
              isOpen={openId === "features"}
              onOpen={() => setOpenId("features")}
              onClose={closeMenu}
            />
            <a
              href="#how"
              className={cn(navLinkClass, "text-muted-foreground hover:text-foreground")}
            >
              How it works
            </a>
            <a
              href="#faq"
              className={cn(navLinkClass, "text-muted-foreground hover:text-foreground")}
            >
              FAQ
            </a>
          </nav>
        ) : (
          <nav aria-label="Main" className="ml-3 hidden items-center gap-0.5 lg:flex">
            {NAV_GROUPS.map((group) => (
              <NavMenu
                key={group.id}
                label={group.label}
                groups={[group]}
                isOpen={openId === group.id}
                onOpen={() => setOpenId(group.id)}
                onClose={closeMenu}
                isActive={isGroupActive(pathname, group)}
              />
            ))}
          </nav>
        )}

        <div className="ml-auto flex items-center gap-2">
          {marketing ? (
            <MarketingAction />
          ) : (
            <div className="hidden lg:block">
              <SessionArea />
            </div>
          )}
          <button
            ref={menuButtonRef}
            type="button"
            aria-label={mobileOpen ? "Close menu" : "Open menu"}
            aria-expanded={mobileOpen}
            aria-controls="site-menu"
            onClick={() => setMobileOpen((open) => !open)}
            className={cn(
              "grid size-9 place-items-center rounded-[5px] text-foreground transition-colors outline-none hover:bg-secondary focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:ring-offset-2 focus-visible:ring-offset-background lg:hidden",
              mobileOpen && "bg-secondary",
            )}
          >
            {mobileOpen ? (
              <X weight="bold" aria-hidden className="size-5" />
            ) : (
              <List weight="bold" aria-hidden className="size-5" />
            )}
          </button>
        </div>
      </div>

      <MobileNav open={mobileOpen} onClose={closeMobile} marketing={marketing} />
    </header>
  );
}
