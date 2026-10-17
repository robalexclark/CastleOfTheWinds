// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:2fbe; signature and types are provisional.
// Calls: [FUN_10a0_14ce, KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK]
// Callers: [FUN_1090_0cd6, FUN_1090_0874]

void __stdcall16far FUN_1090_2fbe(char *param_1)

{
  char cVar1;
  char cVar2;
  int iVar3;
  char *pcVar4;
  bool bVar5;
  int *piVar6;
  int iVar7;
  int *piVar8;
  undefined2 uVar9;
  undefined2 uVar10;
  char local_6;
  char local_5;
  
  cVar1 = param_1[0x16];
  cVar2 = param_1[0x17];
  bVar5 = false;
  if ((*param_1 == '\x10') || ((param_1[0x1b] & 1U) != 0)) {
    local_6 = -1;
    local_5 = -1;
  }
  else if ((param_1[0x1b] & 2U) == 0) {
    local_5 = *param_1;
    local_6 = param_1[1];
  }
  else {
    bVar5 = true;
  }
  uVar9 = 0x2cf0;
  uVar10 = DAT_10f8_4eba;
  piVar6 = (int *)LOCALLOCK();
  iVar3 = *piVar6;
  piVar8 = piVar6 + 2;
  do {
    if (piVar6 + iVar3 + 2 <= piVar8) {
      LOCALUNLOCK(uVar9,DAT_10f8_4eba,uVar10);
      return;
    }
    pcVar4 = (char *)*(undefined2 *)*piVar8;
    if ((bVar5) && ((pcVar4[0x1b] & 2U) != 0)) {
LAB_1090_3077:
      pcVar4[10] = pcVar4[10] | 5;
      pcVar4[0x18] = DAT_10f8_4d1c;
      pcVar4[0x19] = DAT_10f8_4d1d;
    }
    else if (((local_5 == -1) || (local_5 == *pcVar4)) &&
            ((local_6 == -1 || (pcVar4[1] == local_6)))) {
      uVar9 = 0x10a0;
      iVar7 = FUN_10a0_14ce(pcVar4[0x17],pcVar4[0x16],cVar2,cVar1);
      if (iVar7 != 0) goto LAB_1090_3077;
    }
    piVar8 = piVar8 + 1;
  } while( true );
}


