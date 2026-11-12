import { useCallback, useEffect, useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import { AppShell } from "@/shared/layout/AppShell";
import { PageHeader } from "@/shared/layout/PageHeader";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
} from "@/shared/ui/dialog";
import { useAdminStore } from "../stores/useAdminStore";
import {
  fetchAdminQuestions,
  createAdminQuestion,
  updateAdminQuestion,
  deleteAdminQuestion,
} from "../api";
import type { AdminQuestion, CreateQuestionPayload } from "../types";
import { QuestionTable } from "../components/QuestionTable";
import { QuestionForm } from "../components/QuestionForm";
import { BulkImportDialog } from "../components/BulkImportDialog";
import { AdminNav } from "../components/AdminNav";
import { ALL_TOPICS, TOPIC_LABEL } from "@/shared/lib/topics";
import {
  Plus,
  UploadSimple,
  SpinnerGap,
  CaretLeft,
  CaretRight,
  MagnifyingGlass,
} from "@phosphor-icons/react";

export function AdminQuestionsPage() {
  const navigate = useNavigate();
  const isAuthenticated = useAdminStore((state) => state.isAuthenticated);

  const [searchParams, setSearchParams] = useSearchParams();
  const page = Math.max(1, Number(searchParams.get("page") ?? "1") || 1);
  const topic = searchParams.get("topic") ?? "";
  const type = searchParams.get("type") ?? "";
  const status = searchParams.get("status") ?? "";
  const difficulty = searchParams.get("difficulty") ?? "";
  const source = searchParams.get("source") ?? "";
  const query = searchParams.get("q") ?? "";
  const pageSize = 15;

  const [questions, setQuestions] = useState<AdminQuestion[]>([]);
  const [total, setTotal] = useState(0);
  const [search, setSearch] = useState(query);

  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Modal states
  const [isFormOpen, setIsFormOpen] = useState(false);
  const [editingQuestion, setEditingQuestion] = useState<AdminQuestion | null>(null);
  const [isSubmittingForm, setIsSubmittingForm] = useState(false);
  const [isBulkImportOpen, setIsBulkImportOpen] = useState(false);

  useEffect(() => {
    if (!isAuthenticated) {
      navigate("/admin/login?expired=1", { replace: true });
    }
  }, [isAuthenticated, navigate]);

  const updateParams = useCallback((updates: Record<string, string | null>, resetPage = true) => {
    const next = new URLSearchParams(searchParams);
    for (const [key, value] of Object.entries(updates)) {
      if (value) next.set(key, value);
      else next.delete(key);
    }
    if (resetPage && updates.page === undefined) next.set("page", "1");
    setSearchParams(next, { replace: true });
  }, [searchParams, setSearchParams]);

  function setPage(pageNumber: number) {
    updateParams({ page: String(pageNumber) }, false);
  }

  useEffect(() => {
    const timer = window.setTimeout(() => {
      if (search.trim() !== query) {
        updateParams({ q: search.trim() || null });
      }
    }, 300);
    return () => window.clearTimeout(timer);
  }, [search, query, updateParams]);

  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    if (!isAuthenticated) return;

    let isCancelled = false;

    async function loadData() {
      try {
        const res = await fetchAdminQuestions({
          topic: topic || undefined,
          type: type || undefined,
          status: status || undefined,
          difficulty: difficulty || undefined,
          source: source || undefined,
          q: query || undefined,
          page,
          pageSize,
        });

        if (!isCancelled) {
          setQuestions(res.data);
          setTotal(res.meta.total);
          setError(null);
        }
      } catch (err: unknown) {
        if (!isCancelled) {
          setError(
            err instanceof Error ? err.message : "Failed to load admin questions."
          );
        }
      } finally {
        if (!isCancelled) {
          setIsLoading(false);
        }
      }
    }

    void loadData();

    return () => {
      isCancelled = true;
    };
  }, [isAuthenticated, topic, type, status, difficulty, source, query, page, refreshKey]);

  function reloadQuestions() {
    setRefreshKey((k) => k + 1);
  }

  async function handleFormSubmit(payload: CreateQuestionPayload) {
    setIsSubmittingForm(true);
    try {
      if (editingQuestion) {
        await updateAdminQuestion(editingQuestion.id, payload);
      } else {
        await createAdminQuestion(payload);
      }
      setIsFormOpen(false);
      setEditingQuestion(null);
      await reloadQuestions();
    } finally {
      setIsSubmittingForm(false);
    }
  }

  async function handleDelete(id: number) {
    await deleteAdminQuestion(id);
    await reloadQuestions();
  }

  function handleOpenCreate() {
    setEditingQuestion(null);
    setIsFormOpen(true);
  }

  function handleOpenEdit(q: AdminQuestion) {
    setEditingQuestion(q);
    setIsFormOpen(true);
  }

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <AppShell className="max-w-[1200px] py-10 space-y-6">
      <AdminNav current="questions" refreshKey={refreshKey} />
      <PageHeader
        kicker="Admin panel"
        title="Question bank manager"
        description="Manage practice questions, sample test cases, and rubrics."
        actions={
          <>
            <Button
              variant="outline"
              size="sm"
              onClick={() => setIsBulkImportOpen(true)}
            >
              <UploadSimple weight="bold" className="mr-1.5 size-4" />
              Bulk import
            </Button>
            <Button size="sm" onClick={handleOpenCreate}>
              <Plus weight="bold" className="mr-1.5 size-4" />
              Add question
            </Button>
          </>
        }
      />

      {/* Filter / Search Bar */}
      <div className="grid grid-cols-1 gap-3 border-y border-border py-4 sm:grid-cols-2 lg:grid-cols-6">
        <div className="relative sm:col-span-2">
          <label htmlFor="admin-question-search" className="sr-only">Search questions</label>
          <MagnifyingGlass
            weight="bold"
            className="absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
          />
          <Input
            id="admin-question-search"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Search questions..."
            className="pl-9"
          />
        </div>

        <div>
          <label htmlFor="admin-topic-filter" className="sr-only">Topic</label>
          <select id="admin-topic-filter" value={topic} aria-label="Filter by topic" onChange={(e) => updateParams({ topic: e.target.value || null })} className="w-full rounded-md border border-border bg-card px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-primary">
            <option value="">All Topics</option>
            {ALL_TOPICS.map((t) => <option key={t} value={t}>{TOPIC_LABEL[t]}</option>)}
          </select>
        </div>

        <div>
          <label htmlFor="admin-type-filter" className="sr-only">Type</label>
          <select id="admin-type-filter" value={type} aria-label="Filter by type" onChange={(e) => updateParams({ type: e.target.value || null })} className="w-full rounded-md border border-border bg-card px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-primary">
            <option value="">All Types</option>
            <option value="mcq">MCQ</option>
            <option value="coding">Coding</option>
            <option value="interview-prompt">Interview</option>
          </select>
        </div>

        <div>
          <label htmlFor="admin-difficulty-filter" className="sr-only">Difficulty</label>
          <select id="admin-difficulty-filter" value={difficulty} aria-label="Filter by difficulty" onChange={(e) => updateParams({ difficulty: e.target.value || null })} className="w-full rounded-md border border-border bg-card px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-primary">
            <option value="">All Difficulties</option>
            <option value="easy">Easy</option>
            <option value="medium">Medium</option>
            <option value="hard">Hard</option>
          </select>
        </div>

        <div>
          <label htmlFor="admin-status-filter" className="sr-only">Status</label>
          <select id="admin-status-filter" value={status} aria-label="Filter by status" onChange={(e) => updateParams({ status: e.target.value || null })} className="w-full rounded-md border border-border bg-card px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-primary">
            <option value="">All Statuses</option>
            <option value="approved">Approved</option>
            <option value="pending">Pending</option>
            <option value="rejected">Rejected</option>
          </select>
        </div>

        <div>
          <label htmlFor="admin-source-filter" className="sr-only">Source</label>
          <select id="admin-source-filter" value={source} aria-label="Filter by source" onChange={(e) => updateParams({ source: e.target.value || null })} className="w-full rounded-md border border-border bg-card px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-primary">
            <option value="">All Sources</option>
            <option value="admin">Admin</option>
            <option value="community">Community</option>
          </select>
        </div>
      </div>

      {/* Table Content */}
      {isLoading ? (
        <div className="flex flex-col items-center justify-center py-20 text-muted-foreground space-y-3">
          <SpinnerGap weight="bold" className="size-8 animate-spin text-primary" />
          <p className="text-sm">Loading questions...</p>
        </div>
      ) : error ? (
        <div className="border-y border-danger/25 bg-danger-bg/40 px-6 py-8 text-center text-sm text-danger">
          <p className="font-medium">Error loading admin questions</p>
          <p className="mt-1 text-xs">{error}</p>
          <Button
            variant="outline"
            size="sm"
            onClick={reloadQuestions}
            className="mt-4"
          >
            Retry
          </Button>
        </div>
      ) : questions.length === 0 ? (
        <div className="border-y border-border py-16 text-center space-y-3">
          <p className="font-serif text-[26px] text-foreground">No questions found</p>
          <p className="text-sm text-muted-foreground">
            No questions match your filter query.
          </p>
          <Button size="sm" onClick={handleOpenCreate}>
            Add First Question
          </Button>
        </div>
      ) : (
        <QuestionTable
          questions={questions}
          onEdit={handleOpenEdit}
          onDelete={handleDelete}
        />
      )}

      {/* Pagination */}
      {totalPages > 1 && (
        <div className="flex items-center justify-center gap-3 pt-4">
          <Button
            variant="outline"
            size="sm"
            disabled={page <= 1}
            onClick={() => setPage(Math.max(1, page - 1))}
          >
            <CaretLeft weight="bold" className="mr-1 size-3.5" />
            Previous
          </Button>
          <span className="font-mono text-xs text-muted-foreground">
            Page {page} of {totalPages} ({total} items)
          </span>
          <Button
            variant="outline"
            size="sm"
            disabled={page >= totalPages}
            onClick={() => setPage(Math.min(totalPages, page + 1))}
          >
            Next
            <CaretRight weight="bold" className="ml-1 size-3.5" />
          </Button>
        </div>
      )}

      {/* Create / Edit Dialog */}
      <Dialog
        open={isFormOpen}
        onOpenChange={(open) => {
          if (!open) {
            setIsFormOpen(false);
            setEditingQuestion(null);
          }
        }}
      >
        <DialogContent className="max-w-2xl max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle className="font-serif text-2xl font-normal">
              {editingQuestion ? "Edit Question" : "Create New Question"}
            </DialogTitle>
          </DialogHeader>

          <QuestionForm
            initialData={editingQuestion}
            onSubmit={handleFormSubmit}
            onCancel={() => {
              setIsFormOpen(false);
              setEditingQuestion(null);
            }}
            isSubmitting={isSubmittingForm}
          />
        </DialogContent>
      </Dialog>

      {/* Bulk Import Dialog */}
      <BulkImportDialog
        isOpen={isBulkImportOpen}
        onClose={() => setIsBulkImportOpen(false)}
        onSuccess={reloadQuestions}
      />
    </AppShell>
  );
}
