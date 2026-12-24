import { GraduationCap } from "lucide-react";
import { CATEGORY_NAME } from "../../shared/utils/labels";
import { creditsText } from "../../shared/utils/format";

/** Article 9: 146 credit hours, the same for every program. */
const HOURS = [
  { code: "UNIV", hours: 8 },
  { code: "COLL", hours: 30 },
  { code: "MAJOR", hours: 108 },
];
const TOTAL = 146;
/** Cells in each row from the base to the tip, in the shape of the university's emblem. They add up to TOTAL. */
const ROWS = [10, 10, 11, 11, 11, 11, 11, 10, 10, 9, 9, 8, 7, 6, 5, 4, 2, 1];

const categoryOf = (hour) => (hour < 8 ? "UNIV" : hour < 38 ? "COLL" : "MAJOR");

/** Every credit hour of the degree is one cell. They fill from the first year up to graduation. */
function HoursArch() {
  const firstOf = ROWS.map((_, row) => ROWS.slice(0, row).reduce((sum, n) => sum + n, 0));
  return (
    <figure className="hours">
      <div
        className="hours-arch"
        role="img"
        aria-label={`${TOTAL} ساعة معتمدة للتخرج: ${HOURS.map((h) => `${CATEGORY_NAME[h.code]} ${creditsText(h.hours)}`).join("، ")}`}
      >
        {ROWS.map((count, row) => (
          <div key={row} className="hours-row">
            {Array.from({ length: count }, (_, i) => {
              const hour = firstOf[row] + i;
              const isLast = hour === TOTAL - 1;
              return (
                <i
                  key={hour}
                  className={`hour hour-${categoryOf(hour)} ${isLast ? "hour-last" : ""}`}
                  style={{ "--hour": hour }}
                >
                  {isLast && <GraduationCap />}
                </i>
              );
            })}
          </div>
        ))}
      </div>
      <figcaption>
        <p className="hours-total" aria-hidden="true">
          <b /> ساعة معتمدة
        </p>
        <ul>
          {HOURS.map(({ code, hours }) => (
            <li key={code} className={`hours-key-${code}`}>
              <i className={`hour-${code}`} />
              {CATEGORY_NAME[code]}
              <b>{hours}</b>
            </li>
          ))}
        </ul>
      </figcaption>
    </figure>
  );
}

export default HoursArch;
