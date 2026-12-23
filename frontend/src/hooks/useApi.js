import { useCallback, useEffect, useRef, useState } from "react";

/**
 * Loads data for a page. `key` names what is loaded: when it changes, the old answer is dropped at once.
 * `reload` keeps the old data on the screen until the new answer comes.
 */
export function useApi(load, key = "") {
  const [state, setState] = useState({ key: null });
  const [version, setVersion] = useState(0);
  const latest = useRef(load);
  useEffect(() => {
    latest.current = load;
  });

  useEffect(() => {
    let current = true;
    latest.current().then(
      (data) => current && setState({ key, data }),
      (error) => current && setState({ key, error }),
    );
    return () => {
      current = false;
    };
  }, [key, version]);

  const isFresh = state.key === key;
  return {
    data: isFresh ? state.data : undefined,
    error: isFresh ? state.error : undefined,
    loading: !isFresh,
    reload: useCallback(() => setVersion((v) => v + 1), []),
    setData: useCallback((data) => setState({ key, data }), [key]),
  };
}
