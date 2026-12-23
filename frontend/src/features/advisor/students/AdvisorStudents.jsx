import { useState } from "react";
import { Search } from "lucide-react";
import { useSearchParams } from "react-router-dom";
import { STUDENT_COLUMNS } from "./studentColumns";
import { Badge, Button, Card, Empty, Loaded, Page, Table } from "../../../shared/ui";
import { useApi } from "../../../shared/hooks/useApi";
import { getAdvisorStudents } from "../advisorService";
import { LEVELS, levelName } from "../../../shared/utils/format";

const PAGE_SIZE = 10;

function SearchForm({ words: start, onSearch }) {
  const [words, setWords] = useState(start);
  return (
    <form
      className="search-box"
      role="search"
      onSubmit={(e) => {
        e.preventDefault();
        onSearch(words.trim());
      }}
    >
      <Search size={18} />
      <input
        aria-label="ابحث بالاسم أو الرقم الجامعي"
        placeholder="ابحث بالاسم أو الرقم الجامعي"
        value={words}
        onChange={(e) => setWords(e.target.value)}
      />
      <button type="submit" className="text-link">
        بحث
      </button>
    </form>
  );
}

const Filter = ({ label, options, ...rest }) => (
  <select className="filter" aria-label={label} {...rest}>
    <option value="">{label}</option>
    {options.map(([value, text]) => (
      <option key={value} value={value}>
        {text}
      </option>
    ))}
  </select>
);

/** The filters live in the address, so going back from a student's file keeps them. */
function AdvisorStudents() {
  const [params, setParams] = useSearchParams();
  const filters = Object.fromEntries(
    ["search", "level", "program", "isAtRisk"].map((key) => [key, params.get(key) ?? ""]),
  );
  const page = Number(params.get("page")) || 1;
  const query = useApi(
    () => getAdvisorStudents({ ...filters, page, pageSize: PAGE_SIZE }),
    params.toString(),
  );
  // The list of programs stays in place while the next page loads.
  const [programs, setPrograms] = useState([]);
  if (query.data && query.data.programs !== programs) setPrograms(query.data.programs);

  const change = (next) =>
    setParams(Object.fromEntries(Object.entries({ ...filters, ...next }).filter(([, v]) => v)));
  const control = (key) => ({ value: filters[key], onChange: (e) => change({ [key]: e.target.value }) });
  const pages = query.data ? Math.ceil(query.data.totalCount / PAGE_SIZE) : 0;

  return (
    <Page
      title="الطلاب"
      subtitle="الطلاب المسندون إليك حاليًا ضمن الإرشاد الأكاديمي."
      actions={query.data && <Badge type="info" text={`${query.data.totalCount} طالبًا مسندًا`} />}
    >
      <Card title="الطلاب المسندون">
        <div className="filters">
          <SearchForm key={filters.search} words={filters.search} onSearch={(search) => change({ search })} />
          <Filter label="المستوى" options={LEVELS.map((l) => [l, levelName(l)])} {...control("level")} />
          <Filter label="البرنامج" options={programs.map((p) => [p, p])} {...control("program")} />
          <Filter
            label="الحالة الأكاديمية"
            options={[
              ["true", "معرّض للتعثر"],
              ["false", "منتظم"],
            ]}
            {...control("isAtRisk")}
          />
        </div>
        <Loaded query={query}>
          {({ items }) =>
            items.length ? (
              <Table
                label="الطلاب المسندون"
                rows={items}
                columns={STUDENT_COLUMNS}
                rowKey={(s) => s.studentId}
              />
            ) : (
              <Empty title="لا يوجد طلاب بهذه المواصفات" text="غيّر كلمات البحث أو عوامل التصفية." />
            )
          }
        </Loaded>
        {pages > 1 && (
          <nav className="pager" aria-label="صفحات الطلاب">
            <Button small disabled={page <= 1} onClick={() => change({ page: page - 1 })}>
              السابق
            </Button>
            <span>
              صفحة {page} من {pages}
            </span>
            <Button small disabled={page >= pages} onClick={() => change({ page: page + 1 })}>
              التالي
            </Button>
          </nav>
        )}
      </Card>
      <p className="note-box">تقتصر هذه القائمة على الطلاب المسندين إليك في سجل الإرشاد الأكاديمي.</p>
    </Page>
  );
}

export default AdvisorStudents;
