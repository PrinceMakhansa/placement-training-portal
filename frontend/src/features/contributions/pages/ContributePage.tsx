import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { ArrowRight, CheckCircle } from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { PageHeader } from "@/shared/layout/PageHeader";
import { Reveal } from "@/shared/motion/Reveal";
import { Button } from "@/shared/ui/button";
import { toApiError } from "@/shared/api/errors";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { AuthRequiredGate } from "@/features/session/components/AuthRequiredGate";
import { QuestionForm } from "@/features/admin/components/QuestionForm";
import type { CreateQuestionPayload } from "@/features/admin/types";
import { submitContribution } from "../api";
import type { ContributionCreated } from "../types";

export function ContributePage() {
  const navigate = useNavigate();
  const token = useSessionStore((state) => state.token);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [created, setCreated] = useState<ContributionCreated | null>(null);

  if (!token) {
    return (
      <AuthRequiredGate
        title="Pick a nickname to contribute"
        description="Choose a guest nickname or sign in to submit questions and follow their review status."
      />
    );
  }

  async function handleSubmit(payload: CreateQuestionPayload) {
    setIsSubmitting(true);
    setError(null);
    try {
      const result = await submitContribution(payload);
      setCreated(result);
    } catch (err: unknown) {
      setError(toApiError(err).message);
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <AppShell className="max-w-[920px] py-14 space-y-10">
      <PageHeader
        kicker="Community"
        title="Contribute a question"
        description="Add a question to the bank. An admin reviews every submission before it appears in tests or the daily challenge."
      />

      {created ? (
        <Reveal>
          <section className="rounded-xl border border-border bg-card p-8">
            <CheckCircle weight="fill" className="size-8 text-primary" aria-hidden />
            <h2 className="mt-4 font-serif text-2xl text-foreground">Submitted for review</h2>
            <p className="mt-2 max-w-[60ch] text-[15px] leading-relaxed text-body">
              Your question is <span className="font-mono text-primary">pending</span>. It stays
              out of the question pool until an admin approves it.
            </p>
            <div className="mt-6 flex flex-wrap gap-3">
              <Button asChild>
                <Link to="/me/contributions">
                  Track my contributions <ArrowRight className="size-4" />
                </Link>
              </Button>
              <Button variant="outline" onClick={() => setCreated(null)}>
                Submit another
              </Button>
            </div>
          </section>
        </Reveal>
      ) : (
        <Reveal>
          <div className="rounded-xl border border-border bg-card p-6 sm:p-8">
            <p className="mb-6 border-b border-border pb-4 font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
              You can keep up to 10 submissions pending at once
            </p>
            {error ? (
              <div className="mb-5 rounded-md border border-border bg-secondary px-3 py-2 text-sm text-danger">
                {error}
              </div>
            ) : null}
            <QuestionForm
              hideStatus
              onSubmit={handleSubmit}
              onCancel={() => navigate("/questions")}
              isSubmitting={isSubmitting}
            />
          </div>
        </Reveal>
      )}
    </AppShell>
  );
}
