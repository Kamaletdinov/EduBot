module.exports = grammar({
  name: 'botka',

  extras: $ => [/\s/, $.comment],

  rules: {
    source_file: $ => repeat($.statement),

    // Directives
    start_directive: $ => '@start',
    end_directive: $ => '@end',

    // Statements
    statement: $ => choice(
      $.start_directive,
      $.end_directive,
      $.action_statement,
      $.if_statement,
      $.for_statement
    ),

    // Action: вперед 5 / forward 5 (number is required)
    action_statement: $ => seq(
      $.action_type,
      $.number
    ),

    action_type: $ => choice(
      'вперед', 'назад', 'вправо', 'влево',
      'forward', 'backwards', 'right', 'left'
    ),

    number: $ => /\d+/,

    // If statement: если (условие) { блок } иначе { блок }
    if_statement: $ => seq(
      $.if_keyword,
      $.condition,
      $.block,
      optional($.else_clause)
    ),

    if_keyword: $ => choice('если', 'if'),

    else_clause: $ => seq(
      choice('иначе', 'else'),
      $.block
    ),

    // Condition: (монета) / (coin)
    condition: $ => seq(
      '(',
      optional($.not_modifier),
      $.instance,
      ')'
    ),

    not_modifier: $ => choice('не', 'not'),

    instance: $ => choice(
      'монета', 'объект', 'пусто',
      'coin', 'obj', 'space'
    ),

    // For loop: 5 { блок }
    for_statement: $ => seq(
      $.number,
      $.block
    ),

    // Block: { statements }
    block: $ => seq(
      '{',
      repeat($.statement),
      '}'
    ),

    // Comment: // text
    comment: $ => seq('//', /.*/)
  }
});
