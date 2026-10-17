// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:203c; signature and types are provisional.
// Calls: [FUN_1060_0000, KERNEL::LSTRCPY]
// Callers: [FUN_1088_1aee, TEXTFILEWNDPROC]

char * __stdcall16far FUN_1088_203c(char *param_1,char *param_2)

{
  char cVar1;
  char *pcVar2;
  char *pcVar3;
  char *pcVar4;
  int unaff_BP;
  char *pcVar5;
  undefined2 unaff_SS;
  undefined1 local_2e [34];
  char *local_c;
  char *local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  pcVar3 = (char *)0x10f8;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if (*param_1 == '#') {
    pcVar3 = param_1 + 1;
    cVar1 = *pcVar3;
    pcVar2 = pcVar3;
    local_8 = param_2;
    local_c = param_2;
    while ((cVar1 != '#' && (*pcVar2 != '\0'))) {
      if (*pcVar2 == '\r') {
        pcVar5 = pcVar2 + 2;
        if (*pcVar5 == '\r') {
          *param_1 = *pcVar5;
          param_1[1] = pcVar2[3];
          pcVar5 = pcVar2 + 4;
          pcVar4 = param_1 + 2;
          pcVar3 = pcVar4;
        }
        else {
          pcVar4 = param_1 + 1;
          *param_1 = ' ';
        }
      }
      else if (*pcVar2 == '%') {
        pcVar5 = pcVar2 + 2;
        local_6 = FUN_1060_0000(local_2e,0x3e0 - (uint)(DAT_10f8_4d22 == '\0'));
        LSTRCPY(0x1060,local_2e,unaff_SS,param_1);
        pcVar4 = param_1 + local_6 + -1;
        pcVar3 = local_8;
      }
      else {
        *param_1 = *pcVar2;
        pcVar5 = pcVar2 + 1;
        pcVar4 = param_1 + 1;
        pcVar3 = local_8;
      }
      cVar1 = *pcVar5;
      pcVar2 = pcVar5;
      param_1 = pcVar4;
    }
    *param_1 = '\0';
  }
  return pcVar3;
}


