import { FaFacebook, FaTwitter } from "react-icons/fa";
import "./Footer.css";

function Footer() {
  return (
    <footer className="footer">
      <p>جميع الحقوق محفوظة © 2026 مركز تقنية الاتصالات والمعلومات - جامعه الزقازيق</p>
      <div className="footer-social">
        <span>تابعنا</span>
        <span className="footer-divider" />
        <FaFacebook size={20} />
        <FaTwitter size={20} />
      </div>
    </footer>
  );
}

export default Footer;