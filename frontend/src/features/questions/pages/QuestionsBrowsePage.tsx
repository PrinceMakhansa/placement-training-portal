import { useEffect, useState } from "react";
import { AppShell } from "@/shared/layout/AppShell";
import { PageHeader } from "@/shared/layout/PageHeader";
import { Reveal } from "@/shared/motion/Reveal";
import { Button } from "@/shared/ui/button";
import { fetchPublicQuestions } from "../api";
import type { PublicQuestion, QuestionDifficulty, QuestionType } from "../types";
import { QuestionCard } from "../components/QuestionCard";
import { QuestionFilters } from "../components/QuestionFilters";
import { CaretLeft, CaretRight, SpinnerGap } from "@phosphor-icons/react";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { useMyReports } from "@/features/reports/useMyReports";
import { AuthRequiredGate } from "@/features/session/components/AuthRequiredGate";

export function QuestionsBrowsePage() {
  const [questions, setQuestions] = useState<PublicQuestion[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 12;

  const [topic, setTopic] = useState<string | undefined>();
  const [difficulty, setDifficulty] = useState<QuestionDifficulty | undefined>();
  const [type, setType] = useState<QuestionType | undefined>();
  const [search, setSearch] = useState("");
  const [debouncedSearch, setDebouncedSearch] = useState("");

  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const token = useSessionStore((state) => state.token);
  const openModal = useSessionStore((state) => state.openModal);
  const { reportedIds, markReported } = useMyReports(token);

  useEffect(() => {
    const handler = setTimeout(() => {
      setDebouncedSearch(search);
      setPage(1);
    }, 300);
    return () => clearTimeout(handler);
  }, [search]);

  useEffect(() => {
    if (!token) {
      setQuestions([]);
      setTotal(0);
      setError(null);
      setIsLoading(false);
      return;
    }

    let isCancelled = false;

    async function loadQuestions() {
      setIsLoading(true);
      setError(null);

      try {
        const response = await fetchPublicQuestions({
          topic,
          difficulty,
          type,
          q: debouncedSearch.trim() || undefined,
          page,
          pageSize,
        });

        if (!isCancelled) {
          setQuestions(response.data);
          setTotal(response.meta.total);
        }
      } catch (err: unknown) {
        if (!isCancelled) {
          setError(
            err instanceof Error
              ? err.message
              : "Unable to load questions from server."
          );
        }
      } finally {
        if (!isCancelled) {
          setIsLoading(false);
        }
      }
    }

    void loadQuestions();

    return () => {
      isCancelled = true;
    };
  }, [topic, difficulty, type, debouncedSearch, page, token]);

  if (!token) {
    return (
      <AuthRequiredGate
        title="Questions are behind the nickname gate"
        description="Choose a disposable guest nickname or sign in to browse the bank, track attempts, and build your streak."
      />
    );
  }

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  function handleResetFilters() {
    setTopic(undefined);
    setDifficulty(undefined);
    setType(undefined);
    setSearch("");
    setPage(1);
  }

  return (
    <AppShell className="max-w-[1200px] py-14 space-y-10">
      <PageHeader
        kicker="Question bank"
        title="Practice & revision questions"
        description="Browse sanitized placement questions across quantitative aptitude, logical reasoning, verbal, CS fundamentals, and coding problems."
      />

      <Reveal index={1}>
        <QuestionFilters
        selectedTopic={topic}
        onSelectTopic={(t) => {
          setTopic(t);
          setPage(1);
        }}
        selectedDifficulty={difficulty}
        onSelectDifficulty={(d) => {
          setDifficulty(d);
          setPage(1);
        }}
        selectedType={type}
        onSelectType={(ty) => {
          setType(ty);
          setPage(1);
        }}
        searchQuery={search}
        onSearchChange={setSearch}
        onClearFilters={handleResetFilters}
        />
      </Reveal>

      <div className="flex items-center justify-between font-mono text-[12.5px] text-muted-foreground">
        <span>
          Showing {questions.length} of {total} questions
        </span>
        {totalPages > 1 && (
          <span>
            Page {page} of {totalPages}
          </span>
        )}
      </div>

      {isLoading ? (
        <div className="flex flex-col items-center justify-center py-24 text-muted-foreground space-y-3">
          <SpinnerGap weight="bold" className="size-8 animate-spin text-primary" />
          <p className="text-sm">Loading questions...</p>
        </div>
      ) : error ? (
        <div className="border-y border-danger/25 bg-danger-bg/40 px-6 py-8 text-center text-sm text-danger">
          <p className="font-medium">Failed to load questions</p>
          <p className="mt-1 text-xs">{error}</p>
          {error.toLowerCase().includes("session token") ? (
            <div className="mt-4 flex flex-col items-center gap-2">
              <p className="text-xs text-muted-foreground">
                Set a nickname to start browsing and practicing questions.
              </p>
              <Button size="sm" onClick={openModal}>
                Set Nickname
              </Button>
            </div>
          ) : (
            <Button
              variant="outline"
              size="sm"
              onClick={() => setPage(1)}
              className="mt-4"
            >
              Try Again
            </Button>
          )}
        </div>
      ) : questions.length === 0 ? (
        <div className="border-y border-border py-20 text-center space-y-3">
          <p className="font-serif text-[26px] text-foreground">No questions found</p>
          <p className="text-sm text-muted-foreground max-w-sm mx-auto">
            Try adjusting your search criteria or clearing topic and difficulty filters.
          </p>
          <Button variant="outline" size="sm" onClick={handleResetFilters}>
            Clear all filters
          </Button>
        </div>
      ) : (
        <div className="grid grid-cols-1 gap-x-12 md:grid-cols-2">
          {questions.map((q) => (
            <QuestionCard
              key={q.id}
              question={q}
              reported={reportedIds.has(q.id)}
              onReported={markReported}
            />
          ))}
        </div>
      )}

      {totalPages > 1 && (
        <div className="flex items-center justify-center gap-3 pt-6">
          <Button
            variant="outline"
            size="sm"
            disabled={page <= 1}
            onClick={() => setPage((p) => Math.max(1, p - 1))}
          >
            <CaretLeft weight="bold" className="mr-1 size-3.5" />
            Previous
          </Button>
          <span className="font-mono text-xs text-muted-foreground">
            {page} / {totalPages}
          </span>
          <Button
            variant="outline"
            size="sm"
            disabled={page >= totalPages}
            onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
          >
            Next
            <CaretRight weight="bold" className="ml-1 size-3.5" />
          </Button>
        </div>
      )}
    </AppShell>
  );
}
