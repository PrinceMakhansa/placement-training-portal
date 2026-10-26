import { useCallback, useEffect, useState } from "react";
import { fetchMyReports } from "./api";

export function useMyReports(token: string | null) {
  const [reportedIds, setReportedIds] = useState<Set<number>>(new Set());

  useEffect(() => {
    if (!token) {
      setReportedIds(new Set());
      return;
    }

    let cancelled = false;

    fetchMyReports()
      .then((reports) => {
        if (!cancelled) {
          setReportedIds(new Set(reports.map((report) => report.questionId)));
        }
      })
      .catch(() => {
        // A failed lookup only means we might re-offer the report button.
      });

    return () => {
      cancelled = true;
    };
  }, [token]);

  const markReported = useCallback((questionId: number) => {
    setReportedIds((current) => {
      const next = new Set(current);
      next.add(questionId);
      return next;
    });
  }, []);

  return { reportedIds, markReported };
}
