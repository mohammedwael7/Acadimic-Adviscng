import {
  cancelRequest,
  addSuggestedPlan,
  confirmRequest,
  getCurrentPeriod,
  getRequest,
  openDraft,
  saveItems,
} from "./registrationService";
import { useAction } from "../../../shared/hooks/useAction";
import { useApi } from "../../../shared/hooks/useApi";

async function load() {
  const period = await getCurrentPeriod();
  return { period, request: period.request ? await getRequest(period.request.requestId) : null };
}

/**
 * The registration of the signed-in student. The server decides everything: the limits, what may be added, and
 * whether the draft may be confirmed. Every answer replaces the draft on the screen.
 */
export function useRegistration() {
  const query = useApi(load);
  const { run, busy, error, clearError } = useAction();
  const { period, request } = query.data ?? {};

  /** The first change opens the draft, so looking at the page creates nothing. */
  const change = (work) =>
    run(async () => {
      try {
        const draft = request?.status === "Draft" ? request : await openDraft(period.periodId);
        const next = await work(draft);
        query.setData({ period, request: next });
        return next;
      } catch (e) {
        query.reload(); // somebody else changed it, or the draft is new and still empty
        throw e;
      }
    });

  const isDraft = request?.status === "Draft";
  const chosen = isDraft ? request.items : [];
  return {
    query,
    period,
    request,
    busy,
    error,
    clearError,
    isDraft,
    chosen,
    chosenIds: new Set(chosen.map((c) => c.courseId)),
    /** The student changes a registration that was already confirmed. */
    isEditing: Boolean(isDraft && request.confirmedAt),
    addCourse: (id) => change((draft) => saveItems(draft, [...draft.items.map((c) => c.courseId), id])),
    removeCourse: (id) =>
      change((draft) =>
        saveItems(
          draft,
          draft.items.map((c) => c.courseId).filter((x) => x !== id),
        ),
      ),
    addPlan: (setId) => change((draft) => addSuggestedPlan(draft, setId)),
    startEditing: () => change((draft) => draft),
    confirm: () => change(confirmRequest),
    cancel: () =>
      change(async (draft) => {
        await cancelRequest(draft);
        return (await load()).request;
      }),
  };
}
