// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:5488; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1088_1504, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1078_1aa0, FUN_1078_3074, FUN_1078_1142]

void __stdcall16far FUN_1078_5488(char *param_1)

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
  if (*param_1 == '\x10') {
    if (param_1[1] == -0x78) {
LAB_1078_54d8:
      local_5 = *param_1;
      local_6 = param_1[1];
      goto LAB_1078_54e5;
    }
  }
  else if ((param_1[0x1b] & 1U) == 0) {
    if ((param_1[0x1b] & 2U) != 0) {
      bVar5 = true;
      goto LAB_1078_54e5;
    }
    goto LAB_1078_54d8;
  }
  local_6 = -1;
  local_5 = -1;
LAB_1078_54e5:
  uVar9 = 0x32f0;
  uVar10 = DAT_10d8_4fd2;
  piVar6 = (int *)LOCALLOCK();
  iVar3 = *piVar6;
  piVar8 = piVar6 + 2;
  do {
    if (piVar6 + iVar3 + 2 <= piVar8) {
      LOCALUNLOCK(uVar9,DAT_10d8_4fd2,uVar10);
      return;
    }
    pcVar4 = (char *)*(undefined2 *)*piVar8;
    if ((bVar5) && ((pcVar4[0x1b] & 2U) != 0)) {
LAB_1078_554b:
      pcVar4[10] = pcVar4[10] | 5;
      pcVar4[0x18] = DAT_10d8_4e22;
      pcVar4[0x19] = DAT_10d8_4e23;
    }
    else if (((local_5 == -1) || (local_5 == *pcVar4)) &&
            ((local_6 == -1 || (pcVar4[1] == local_6)))) {
      uVar9 = 0x1088;
      iVar7 = FUN_1088_1504(pcVar4[0x17],pcVar4[0x16],cVar2,cVar1);
      if (iVar7 != 0) goto LAB_1078_554b;
    }
    piVar8 = piVar8 + 1;
  } while( true );
}


