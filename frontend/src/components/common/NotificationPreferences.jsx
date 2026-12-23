import { useAction } from "../../hooks/useAction";
import { useApi } from "../../hooks/useApi";
import { getPreferences, savePreferences } from "../../services/notifications";
import { ErrorAlert, Loaded } from "../ui";

function NotificationPreferences() {
  const query = useApi(getPreferences);
  const { run, busy, error } = useAction();
  const change = async (emailEnabled) => {
    const saved = await run(() => savePreferences({ emailEnabled }));
    if (saved) query.setData(saved);
  };
  return (
    <Loaded query={query}>
      {({ emailEnabled }) => (
        <>
          <ErrorAlert error={error} />
          <label className="check">
            <input
              type="checkbox"
              checked={emailEnabled}
              disabled={busy}
              onChange={(e) => change(e.target.checked)}
            />
            إرسال الإشعارات إلى البريد الجامعي
          </label>
          <p className="muted">تُحفظ الإشعارات داخل النظام دائمًا، حتى مع إيقاف البريد.</p>
        </>
      )}
    </Loaded>
  );
}

export default NotificationPreferences;
