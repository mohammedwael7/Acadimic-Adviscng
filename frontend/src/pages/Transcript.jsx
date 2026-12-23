import TranscriptView from "../components/academic/TranscriptView";
import { Loaded, Page } from "../components/ui";
import { useApi } from "../hooks/useApi";
import { getTranscript } from "../services/students";

function Transcript() {
  const query = useApi(getTranscript);
  return (
    <Page title="السجل الأكاديمي" subtitle="النتائج المنشورة حسب العام والفصل الدراسي · الأقدم أولًا">
      <Loaded query={query}>{(transcript) => <TranscriptView transcript={transcript} />}</Loaded>
    </Page>
  );
}

export default Transcript;
