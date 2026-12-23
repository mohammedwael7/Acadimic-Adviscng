import { useState } from "react";
import { CalendarDays, Search } from "lucide-react";
import { Link, useSearchParams } from "react-router-dom";
import {
  CODE,
  CREDITS,
  PREREQUISITES,
  action,
  blocked,
  byCourse,
  status,
} from "../../../shared/academic/courseColumns";
import { Badge, Button, Card, Empty, Loaded, Page, Table } from "../../../shared/ui";
import { useApi } from "../../../shared/hooks/useApi";
import { getEligibleCourses, getEnrollments, searchCourses } from "../../../shared/services/students";

const NAME = {
  head: "اسم المقرر",
  main: true,
  cell: (c) => (
    <>
      <Link className="text-link" to={`/courses/${c.courseId}`}>
        {c.name}
      </Link>
      {c.blockReason && <small>{c.blockReason}</small>}
    </>
  ),
};
const AVAILABILITY = action((c) =>
  c.isEligible ? <Badge type="success" text="متاح" /> : <Badge type="error" text="متطلب ناقص" />,
);

function Results({ search }) {
  const query = useApi(() => searchCourses(search), search);
  return (
    <Card title={`نتائج البحث عن «${search}»`}>
      <Loaded query={query}>
        {(found) =>
          found.length ? (
            <Table
              label="نتائج البحث"
              rows={found}
              rowKey={byCourse}
              columns={[NAME, CODE, CREDITS, PREREQUISITES]}
            />
          ) : (
            <Empty title="لا يوجد مقرر بهذا الاسم أو الكود" />
          )
        }
      </Loaded>
    </Card>
  );
}

function Mine() {
  const enrolled = useApi(getEnrollments);
  const eligible = useApi(getEligibleCourses);
  return (
    <Loaded query={[enrolled, eligible]}>
      {(mine, courses) => (
        <>
          <Card title="مقررات الفصل الحالي" note="انقر المقرر لعرض تفاصيله.">
            {mine.items.length ? (
              <Table
                label="مقررات الفصل الحالي"
                rows={mine.items}
                rowKey={byCourse}
                columns={[NAME, CODE, CREDITS, PREREQUISITES, status("قيد الدراسة", "info")]}
              />
            ) : (
              <Empty
                icon={CalendarDays}
                title="لم تختر أي مقررات بعد"
                text="استعرض المقررات المتاحة لك وابدأ الاختيار."
              />
            )}
          </Card>
          {!mine.items.length && courses.length > 0 && (
            <Card title="المقررات المتاحة لك">
              <Table
                label="المقررات المتاحة لك"
                rows={courses}
                rowKey={byCourse}
                rowClass={blocked}
                columns={[NAME, CODE, CREDITS, PREREQUISITES, AVAILABILITY]}
              />
            </Card>
          )}
        </>
      )}
    </Loaded>
  );
}

function SearchForm({ search, onSearch }) {
  const [words, setWords] = useState(search);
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
        aria-label="ابحث باسم المقرر أو الكود"
        placeholder="ابحث باسم المقرر أو الكود"
        value={words}
        onChange={(e) => setWords(e.target.value)}
      />
      <button type="submit" className="text-link">
        بحث
      </button>
    </form>
  );
}

function Courses() {
  const [params, setParams] = useSearchParams();
  const search = params.get("search") ?? "";
  return (
    <Page
      title="المقررات الدراسية"
      subtitle="استكشف المقررات ومتطلباتها السابقة"
      actions={
        <Button variant="accent" arrow to="/course-registration">
          تسجيل المقررات المتاحة
        </Button>
      }
    >
      <SearchForm
        key={search}
        search={search}
        onSearch={(words) => setParams(words ? { search: words } : {})}
      />
      {search ? <Results search={search} /> : <Mine />}
    </Page>
  );
}

export default Courses;
