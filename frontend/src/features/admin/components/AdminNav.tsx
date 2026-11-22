import { useEffect, useState } from "react";
import { NavLink } from "react-router-dom";
import { Flag, ListChecks, NotePencil, SignOut, SquaresFour } from "@phosphor-icons/react";
import { Button } from "@/shared/ui/button";
import { cn } from "@/shared/lib/utils";
import { useAdminStore } from "../stores/useAdminStore";
import { fetchAdminReports } from "@/features/reports/api";
import { fetchAdminContributions } from "@/features/contributions/api";

type AdminNavProps = {
  current: "overview" | "questions" | "reports" | "contributions";
  refreshKey?: number;
};

const LINKS = [
  { to: "/admin", label: "Overview", key: "overview", icon: SquaresFour },
  { to: "/admin/questions", label: "Questions", key: "questions", icon: ListChecks },
  { to: "/admin/contributions", label: "Contributions", key: "contributions", icon: NotePencil },
  { to: "/admin/reports", label: "Reports", key: "reports", icon: Flag },
] as const;

export function AdminNav({ current, refreshKey = 0 }: AdminNavProps) {
  const logout = useAdminStore((state) => state.logout);
  const [openReports, setOpenReports] = useState<number | null>(null);
  const [pendingContributions, setPendingContributions] = useState<number | null>(null);

  useEffect(() => {
    let cancelled = false;
    fetchAdminReports({ status: "open", page: 1, pageSize: 1 })
      .then((response) => {
        if (!cancelled) setOpenReports(response.meta.total);
      })
      .catch(() => {
        if (!cancelled) setOpenReports(null);
      });
    fetchAdminContributions("pending", 1, 1)
      .then((response) => {
        if (!cancelled) setPendingContributions(response.meta.total);
      })
      .catch(() => {
        if (!cancelled) setPendingContributions(null);
      });
    return () => {
      cancelled = true;
    };
  }, [refreshKey]);

  const currentLabel = LINKS.find((link) => link.key === current)?.label;

  return (
    <nav
      aria-label="Admin sections"
      className="overflow-hidden rounded-2xl border border-border bg-card shadow-[0_2px_8px_rgba(0,0,0,0.04)]"
    >
      <div className="flex flex-col gap-3 p-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex min-w-0 flex-wrap items-center gap-3">
          <div className="min-w-0 border-r border-border pr-3">
            <p className="font-mono text-[9px] uppercase text-muted-foreground">Admin desk</p>
            <p className="truncate font-medium text-sm text-foreground">{currentLabel}</p>
          </div>

          <div className="flex items-center gap-1 rounded-xl bg-secondary p-1">
            {LINKS.map((link) => {
              const Icon = link.icon;
              const active = current === link.key;
              return (
                <NavLink
                  key={link.key}
                  to={link.to}
                  className={({ isActive }) =>
                    cn(
                      "inline-flex h-8 items-center gap-1.5 rounded-lg px-2.5 font-mono text-[10px] uppercase text-muted-foreground transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/50",
                      (isActive || active) && "bg-card text-foreground shadow-[0_1px_4px_rgba(0,0,0,0.08)]",
                    )
                  }
                >
                  <Icon weight="bold" className="size-3.5" aria-hidden />
                  <span>{link.label}</span>
                  {link.key === "contributions" && pendingContributions !== null && pendingContributions > 0 && (
                    <span className="min-w-5 rounded-full bg-primary/10 px-1.5 py-0.5 text-center text-[9px] font-semibold leading-none text-primary">
                      {pendingContributions}
                    </span>
                  )}
                  {link.key === "reports" && openReports !== null && openReports > 0 && (
                    <span className="min-w-5 rounded-full bg-danger-bg px-1.5 py-0.5 text-center text-[9px] font-semibold leading-none text-danger">
                      {openReports}
                    </span>
                  )}
                </NavLink>
              );
            })}
          </div>
        </div>

        <Button
          variant="ghost"
          size="sm"
          onClick={logout}
          className="shrink-0 self-end text-muted-foreground hover:bg-danger-bg hover:text-danger sm:self-auto"
        >
          <SignOut weight="bold" />
          <span className="hidden sm:inline">Sign out</span>
        </Button>
      </div>
    </nav>
  );
}
