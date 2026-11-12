import type { ReactNode } from "react";
import { Link } from "react-router-dom";
import { ArrowRight, Fire } from "@phosphor-icons/react";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from "@/shared/ui/dialog";
import { Button } from "@/shared/ui/button";
import { DailyChallengeCard } from "@/features/daily/components/DailyChallengeCard";

export function DailyQuestionDialog({ trigger }: { trigger: ReactNode }) {
  return (
    <Dialog>
      <DialogTrigger asChild>{trigger}</DialogTrigger>
      <DialogContent className="max-h-[90vh] max-w-2xl gap-4 overflow-y-auto border-warning/25 bg-warning-bg/20 p-4 sm:p-5">
        <DialogHeader className="flex-row items-center gap-3 text-left">
          <span className="flex size-10 shrink-0 items-center justify-center rounded-lg bg-warning-bg text-warning">
            <Fire weight="bold" className="size-5" aria-hidden />
          </span>
          <span>
            <DialogTitle className="font-serif text-xl text-foreground">Question of the day</DialogTitle>
            <DialogDescription className="mt-1 text-xs leading-relaxed">
              One question for everyone. Answer it, keep the streak alive, and move on.
            </DialogDescription>
          </span>
        </DialogHeader>
        <DailyChallengeCard compact />
        <DialogFooter>
          <Button asChild className="w-full sm:min-w-64">
            <Link to="/daily" className="justify-center">
              Open full challenge
              <ArrowRight weight="bold" />
            </Link>
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
