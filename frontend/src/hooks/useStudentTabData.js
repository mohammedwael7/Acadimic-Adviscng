import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

// بيحمّل بيانات تاب في ملف الطالب عند المرشد بالـ id اللي جاي من الـ Outlet
// الرجوع: undefined = بيحمّل، null = مفيش بيانات
export function useStudentTabData(load) {
  const { id } = useOutletContext();
  const [state, setState] = useState({ id: null, data: undefined });
  useEffect(() => {
    let alive = true;
    load(id)
      .then((d) => alive && setState({ id, data: d ?? null }))
      .catch(() => alive && setState({ id, data: null }));
    return () => {
      alive = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id]);
  return state.id === id ? state.data : undefined;
}
