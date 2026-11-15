import ReactMarkdown from 'react-markdown'

/** Рендерить markdown відповіді асистента: жирний, курсив, код, списки. Посилань немає. */
export function SimpleMarkdown({ text }: { text: string }) {
  return (
    <div className="ps-chat-text">
      <ReactMarkdown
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
