// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1018:02de; signature and types are provisional.
// Calls: [FUN_1060_0808, USER::SENDDLGITEMMESSAGE, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK, FUN_1050_196c, FUN_1048_4fd4]
// Callers: [SELECTOBJDLGPROC]

void __stdcall16far FUN_1018_02de(byte param_1)

{
  int iVar1;
  int iVar2;
  char *pcVar3;
  int *piVar4;
  int unaff_BP;
  char *pcVar5;
  undefined2 *puVar6;
  undefined2 uVar7;
  undefined2 uVar8;
  undefined2 uVar9;
  undefined2 unaff_SS;
  undefined1 local_210 [256];
  undefined1 local_110 [256];
  int local_10;
  uint local_e;
  int local_c;
  undefined2 local_a;
  char *local_8;
  char *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar7 = 0x32f0;
  uVar9 = DAT_10d8_4ef0;
  iVar1 = LOCALLOCK();
  local_8 = (char *)(iVar1 + 0x73);
  pcVar3 = (char *)(iVar1 + 0x28);
  local_a = 0;
  local_6 = pcVar3;
  if (pcVar3 < local_8) {
    puVar6 = (undefined2 *)&DAT_10d8_078e;
    local_10 = iVar1;
    do {
      if (*(int *)(pcVar3 + 3) != 0) {
        if ((param_1 & 2) == 0) {
LAB_1018_034f:
          if (((param_1 & 0x10) == 0) ||
             (((*(byte *)(**(int **)(pcVar3 + 3) + 9) & 6) == 4 &&
              ((*(byte *)(**(int **)(pcVar3 + 3) + 9) & 1) != 0)))) {
            FUN_1060_0808(0,0,local_110,*(undefined2 *)(pcVar3 + 3));
            FUN_1048_4fd4(0,0,0,local_110,*puVar6,0x40,local_210);
            uVar7 = 0x32f0;
            SENDDLGITEMMESSAGE(0x1048,local_210,unaff_SS,0,0x401,100);
          }
        }
        else if ((*(byte *)(**(int **)(pcVar3 + 3) + 9) & 1) == 0) {
          uVar7 = 0x1050;
          iVar1 = FUN_1050_196c(0,**(undefined2 **)(pcVar3 + 3));
          if ((iVar1 == 0) || ((*(byte *)(**(int **)(pcVar3 + 3) + 8) & 0x20) != 0))
          goto LAB_1018_034f;
        }
      }
      puVar6 = puVar6 + 5;
      pcVar3 = pcVar3 + 5;
      iVar1 = local_10;
    } while (pcVar3 < local_8);
  }
  if (((param_1 & 1) != 0) && (*(int *)(iVar1 + 0x3f) != 0)) {
    uVar8 = 0x32f0;
    pcVar3 = (char *)LOCALLOCK(uVar7,*(undefined2 *)(iVar1 + 0x3f),uVar9);
    if (*pcVar3 == '\x0f') {
      pcVar5 = pcVar3 + 0x28;
      local_a = 1;
      local_8 = pcVar3 + *(int *)(pcVar3 + 0x26) * 5 + 0x28;
      if (pcVar5 < local_8) {
        iVar2 = 1;
        local_10 = iVar1;
        local_6 = pcVar5;
        do {
          if (*(int *)(pcVar5 + 3) != 0) {
            if ((param_1 & 2) == 0) {
LAB_1018_044a:
              if (((param_1 & 0x10) == 0) ||
                 (((*(byte *)(**(int **)(pcVar5 + 3) + 9) & 6) == 4 &&
                  ((*(byte *)(**(int **)(pcVar5 + 3) + 9) & 1) != 0)))) {
                FUN_1060_0808(0,0,local_110,*(undefined2 *)(pcVar5 + 3));
                FUN_1048_4fd4(0,0,0,local_110,iVar2,0x41,local_210);
                uVar8 = 0x32f0;
                SENDDLGITEMMESSAGE(0x1048,local_210,unaff_SS,0,0x401,100);
              }
            }
            else if ((*(byte *)(**(int **)(pcVar5 + 3) + 9) & 1) == 0) {
              uVar8 = 0x1050;
              iVar1 = FUN_1050_196c(0,**(undefined2 **)(pcVar5 + 3));
              if ((iVar1 == 0) || ((*(byte *)(**(int **)(pcVar5 + 3) + 8) & 0x20) != 0))
              goto LAB_1018_044a;
            }
          }
          iVar2 = iVar2 + 1;
          pcVar5 = pcVar5 + 5;
          iVar1 = local_10;
        } while (pcVar5 < local_8);
      }
    }
    uVar9 = *(undefined2 *)(iVar1 + 0x3f);
    uVar7 = 0x32f0;
    LOCALUNLOCK(uVar8,uVar9);
  }
  if (((param_1 & 8) != 0) && (*(int *)(iVar1 + 0x6c) != 0)) {
    uVar8 = 0x32f0;
    pcVar3 = (char *)LOCALLOCK(uVar7,*(undefined2 *)(iVar1 + 0x6c),uVar9);
    if (*pcVar3 == '\x10') {
      pcVar5 = pcVar3 + 0x28;
      local_a = 1;
      local_8 = pcVar3 + *(int *)(pcVar3 + 0x24) * 5 + 0x28;
      if (pcVar5 < local_8) {
        iVar2 = 1;
        local_10 = iVar1;
        local_6 = pcVar5;
        do {
          if (*(int *)(pcVar5 + 3) != 0) {
            if ((param_1 & 2) == 0) {
LAB_1018_054a:
              if (((param_1 & 0x10) == 0) ||
                 (((*(byte *)(**(int **)(pcVar5 + 3) + 9) & 6) == 4 &&
                  ((*(byte *)(**(int **)(pcVar5 + 3) + 9) & 1) != 0)))) {
                FUN_1060_0808(0,0,local_110,*(undefined2 *)(pcVar5 + 3));
                FUN_1048_4fd4(0,0,0,local_110,iVar2,99,local_210);
                uVar8 = 0x32f0;
                SENDDLGITEMMESSAGE(0x1048,local_210,unaff_SS,0,0x401,100);
              }
            }
            else if ((*(byte *)(**(int **)(pcVar5 + 3) + 9) & 1) == 0) {
              uVar8 = 0x1050;
              iVar1 = FUN_1050_196c(0,**(undefined2 **)(pcVar5 + 3));
              if ((iVar1 == 0) || ((*(byte *)(**(int **)(pcVar5 + 3) + 8) & 0x20) != 0))
              goto LAB_1018_054a;
            }
          }
          iVar2 = iVar2 + 1;
          pcVar5 = pcVar5 + 5;
          iVar1 = local_10;
        } while (pcVar5 < local_8);
      }
    }
    uVar7 = 0x32f0;
    LOCALUNLOCK(uVar8,*(undefined2 *)(iVar1 + 0x6c));
  }
  LOCALUNLOCK(uVar7,DAT_10d8_4ef0);
  if (((param_1 & 4) != 0) &&
     (local_e = (uint)*(byte *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf4),
     local_e != 0)) {
    puVar6 = (undefined2 *)&DAT_10d8_4a66 + local_e;
    iVar1 = 0x60f;
    local_c = LOCALLOCK(0x32f0,*puVar6);
    piVar4 = (int *)(local_c + 2);
    if (*piVar4 != 0) {
      uVar9 = 0x32f0;
      iVar1 = LOCALLOCK(0x32f0,*piVar4);
      local_8 = (char *)(iVar1 + *(int *)(iVar1 + 0x24) * 5 + 0x28);
      pcVar3 = (char *)(iVar1 + 0x28);
      local_a = 1;
      local_6 = pcVar3;
      if (pcVar3 < local_8) {
        iVar1 = 1;
        do {
          if (*(int *)(pcVar3 + 3) != 0) {
            if ((param_1 & 2) == 0) {
LAB_1018_068d:
              if (((param_1 & 0x10) == 0) ||
                 (((*(byte *)(**(int **)(pcVar3 + 3) + 9) & 6) == 4 &&
                  ((*(byte *)(**(int **)(pcVar3 + 3) + 9) & 1) != 0)))) {
                FUN_1060_0808(0,0,local_110,*(undefined2 *)(pcVar3 + 3));
                FUN_1048_4fd4(0,0,0,local_110,iVar1,0x4a,local_210);
                uVar9 = 0x32f0;
                SENDDLGITEMMESSAGE(0x1048,local_210,unaff_SS,0,0x401,100);
              }
            }
            else if ((*(byte *)(**(int **)(pcVar3 + 3) + 9) & 1) == 0) {
              uVar9 = 0x1050;
              iVar2 = FUN_1050_196c(0,**(undefined2 **)(pcVar3 + 3));
              if ((iVar2 == 0) || ((*(byte *)(**(int **)(pcVar3 + 3) + 8) & 0x20) != 0))
              goto LAB_1018_068d;
            }
          }
          iVar1 = iVar1 + 1;
          pcVar3 = pcVar3 + 5;
        } while (pcVar3 < local_8);
      }
      iVar1 = *piVar4;
      LOCALUNLOCK(uVar9,iVar1);
    }
    LOCALUNLOCK(0x32f0,*puVar6,iVar1);
  }
  return;
}


