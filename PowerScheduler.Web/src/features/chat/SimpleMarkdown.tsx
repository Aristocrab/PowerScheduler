import ReactMarkdown from 'react-markdown'
import remarkGfm from 'remark-gfm'

/** Рендерить markdown відповіді асистента: жирний, курсив, код, списки. Посилань немає. */
export function SimpleMarkdown({ text }: { text: string }) {
  return (
    <div className="ps-chat-text">
      <ReactMarkdown
        remarkPlugins={[remarkGfm]}
        components={{
          // посилання вимикаємо: текст посилання залишається, але без <a>
          a: ({ children }) => <span>{children}</span>,
        }}
      >
        {text}
      </ReactMarkdown>
    </div>
  )
}
