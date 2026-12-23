import TranscriptView from "../../../shared/academic/TranscriptView";
import { Loaded, Page } from "../../../shared/ui";
import { useApi } from "../../../shared/hooks/useApi";
import { getTranscript } from "../../../shared/services/students";

function Transcript() {
  const query = useApi(getTranscript);
  return (
    <Page title="السجل الأكاديمي" subtitle="النتائج المنشورة حسب العام والفصل الدراسي · الأقدم أولًا">
      <Loaded query={query}>{(transcript) => <TranscriptView transcript={transcript} />}</Loaded>
    </Page>
  );
}

export default Transcript;
