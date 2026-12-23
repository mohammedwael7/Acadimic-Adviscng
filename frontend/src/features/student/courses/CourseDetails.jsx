import { useParams } from "react-router-dom";
import { Actions, Badge, Button, Card, Details, Loaded, Page } from "../../../shared/ui";
import { useApi } from "../../../shared/hooks/useApi";
import { getCourse } from "../../../shared/services/students";
import { creditsText, levelName, termName } from "../../../shared/utils/format";

/** Shows what the server knows about the course, and leaves the rest out. */
function CourseDetails() {
  const { id } = useParams();
  const query = useApi(() => getCourse(id), id);
  return (
    <Page title="تفاصيل المقرر" subtitle={query.data && `${query.data.name} · ${query.data.code}`}>
      <Loaded query={query}>
        {(c) => (
          <>
            <Card
              title={`${c.name} · ${c.code}`}
              badge={c.isAvailable ? { text: "متاح للتسجيل", type: "success" } : null}
            >
              {c.blockReason && <p className="muted">{c.blockReason}</p>}
              <Details
                rows={[
                  ["عدد الساعات", creditsText(c.credits)],
                  ["المستوى والفصل", c.level && `المستوى ${levelName(c.level)} · ${termName(c.term)}`],
                  [
                    "المتطلب السابق",
                    c.prerequisites.length ? (
                      <span className="badges">
                        {c.prerequisites.map((p) => (
                          <span key={p.code} className="badges">
                            <span>{`${p.name} (${p.code})`}</span>
                            <Badge
                              {...(p.isPassed
                                ? { text: "مجتازة", type: "success" }
                                : { text: "لم تُجتز", type: "error" })}
                            />
                          </span>
                        ))}
                      </span>
                    ) : (
                      "لا يوجد"
                    ),
                  ],
                ]}
              />
              {c.descriptionAr && (
                <>
                  <h3>وصف المقرر</h3>
                  <p>{c.descriptionAr}</p>
                </>
              )}
            </Card>
            <Actions>
              <Button arrow to="/courses">
                العودة إلى المقررات
              </Button>
              <Button variant="accent" arrow to="/course-registration">
                الانتقال إلى التسجيل
              </Button>
            </Actions>
          </>
        )}
      </Loaded>
    </Page>
  );
}

export default CourseDetails;
